using BuildingBlocks.Contracts;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client.Events;
using RabbitMQ.Client;

namespace BuildingBlocks.Messaging.RabbitMq;

internal sealed class RabbitMqConsumer<TEvent> : BackgroundService
	where TEvent : IIntegrationEvent
{
	private static readonly TimeSpan ReconnectDelay = TimeSpan.FromSeconds(5);

	private readonly RabbitMqConnectionProvider _connectionProvider;
	private readonly IServiceScopeFactory _scopeFactory;
	private readonly RabbitMqOptions _options;
	private readonly ILogger<RabbitMqConsumer<TEvent>> _logger;
	private readonly string _queueName;

	public RabbitMqConsumer(
		RabbitMqConnectionProvider connectionProvider,
		IServiceScopeFactory scopeFactory,
		IOptions<RabbitMqOptions> options,
		ILogger<RabbitMqConsumer<TEvent>> logger,
		string queueName)
	{
		_connectionProvider = connectionProvider;
		_scopeFactory = scopeFactory;
		_options = options.Value;
		_logger = logger;
		_queueName = queueName;
	}

	protected override async Task ExecuteAsync(CancellationToken stoppingToken)
	{
		while (!stoppingToken.IsCancellationRequested)
		{
			try
			{
				await ConsumeAsync(stoppingToken);
			}
			catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
			{
				return;
			}
			catch (Exception exception)
			{
				_logger.LogWarning(
					exception,
					"Could not consume {Queue}. Retrying in {Delay}",
					_queueName,
					ReconnectDelay);

				await Task.Delay(ReconnectDelay, stoppingToken);
			}
		}
	}

	private async Task ConsumeAsync(CancellationToken stoppingToken)
	{
		var connection = await _connectionProvider.GetConnectionAsync(stoppingToken);

		await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);

		await RabbitMqTopology.DeclareConsumerQueueAsync(
			channel,
			_options,
			_queueName,
			TEvent.EventName,
			stoppingToken);

		await channel.BasicQosAsync(
			prefetchSize: 0,
			prefetchCount: 1,
			global: false,
			stoppingToken);

		var consumer = new AsyncEventingBasicConsumer(channel);

		consumer.ReceivedAsync += (_, delivery) => HandleDeliveryAsync(
			channel,
			delivery,
			stoppingToken);

		await channel.BasicConsumeAsync(
			_queueName,
			autoAck: false,
			consumer: consumer,
			cancellationToken: stoppingToken);

		_logger.LogInformation(
			"Consuming {EventName} from {Queue}",
			TEvent.EventName,
			_queueName);

		var closed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

		channel.ChannelShutdownAsync += (_, _) =>
		{
			closed.TrySetResult();

			return Task.CompletedTask;
		};

		await closed.Task.WaitAsync(stoppingToken);

		throw new InvalidOperationException($"Channel for {_queueName} was closed.");
	}

	private async Task HandleDeliveryAsync(
		IChannel channel,
		BasicDeliverEventArgs delivery,
		CancellationToken stoppingToken)
	{
		var context = new IncomingMessageContext(
			delivery.BasicProperties.MessageId ?? string.Empty,
			delivery.BasicProperties.Type ?? TEvent.EventName,
			delivery.BasicProperties.CorrelationId,
			delivery.Redelivered);

		using var logScope = _logger.BeginScope(new Dictionary<string, object?>
		{
			["MessageId"] = context.MessageId,
			["EventName"] = context.EventName,
			["CorrelationId"] = context.CorrelationId
		});

		try
		{
			var integrationEvent = MessageSerializer.Deserialize<TEvent>(delivery.Body.Span);

			await using var scope = _scopeFactory.CreateAsyncScope();

			var handler = scope.ServiceProvider.GetRequiredService<IIntegrationEventHandler<TEvent>>();

			await handler.HandleAsync(
				integrationEvent,
				context,
				stoppingToken);

			await channel.BasicAckAsync(
				delivery.DeliveryTag,
				multiple: false,
				stoppingToken);

			_logger.LogInformation(
				"Handled {EventName} {MessageId}",
				context.EventName,
				context.MessageId);
		}
		catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
		{
			_logger.LogError(
				exception,
				"Failed to handle {EventName} {MessageId}. Moving it to the dead-letter queue",
				context.EventName,
				context.MessageId);

			await channel.BasicNackAsync(
				delivery.DeliveryTag,
				multiple: false,
				requeue: false,
				CancellationToken.None);
		}
	}
}
