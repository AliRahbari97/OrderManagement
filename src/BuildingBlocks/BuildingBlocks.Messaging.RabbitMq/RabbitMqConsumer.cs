using System.Diagnostics;
using System.Text;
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
	private readonly RetryPolicy _retryPolicy;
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
		_retryPolicy = new RetryPolicy(_options.EffectiveRetryDelays);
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

		// Retries are published on their own channel with publisher confirms: the original is only
		// acknowledged once RabbitMQ has stored the copy waiting for the next attempt.
		await using var retryChannel = await connection.CreateChannelAsync(
			new CreateChannelOptions(
				publisherConfirmationsEnabled: true,
				publisherConfirmationTrackingEnabled: true),
			stoppingToken);

		await RabbitMqTopology.DeclareConsumerQueueAsync(
			channel,
			_options,
			_queueName,
			TEvent.EventName,
			_retryPolicy.Delays,
			stoppingToken);

		await channel.BasicQosAsync(
			prefetchSize: 0,
			prefetchCount: 1,
			global: false,
			stoppingToken);

		var consumer = new AsyncEventingBasicConsumer(channel);

		consumer.ReceivedAsync += (_, delivery) => HandleDeliveryAsync(
			channel,
			retryChannel,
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
		IChannel retryChannel,
		BasicDeliverEventArgs delivery,
		CancellationToken stoppingToken)
	{
		var context = new IncomingMessageContext(
			delivery.BasicProperties.MessageId ?? string.Empty,
			delivery.BasicProperties.Type ?? TEvent.EventName,
			delivery.BasicProperties.CorrelationId,
			delivery.Redelivered,
			_queueName,
			RetryPolicy.ReadAttempt(delivery.BasicProperties.Headers));

		// The span is a child of the publisher's, so the handler's work (and anything it publishes) joins the trace.
		using var activity = MessagingTelemetry.Source.StartActivity(
			$"{context.EventName} process",
			ActivityKind.Consumer,
			MessagingTelemetry.ParentFrom(TraceParentOf(delivery.BasicProperties.Headers)));

		activity?.SetTag("messaging.system", "rabbitmq");
		activity?.SetTag("messaging.operation.type", "process");
		activity?.SetTag("messaging.destination.name", _queueName);
		activity?.SetTag("messaging.message.id", context.MessageId);
		activity?.SetTag("messaging.message.conversation_id", context.CorrelationId);
		activity?.SetTag("messaging.rabbitmq.attempt", context.Attempt);

		using var logScope = _logger.BeginScope(new Dictionary<string, object?>
		{
			["MessageId"] = context.MessageId,
			["EventName"] = context.EventName,
			["CorrelationId"] = context.CorrelationId,
			["Attempt"] = context.Attempt
		});

		try
		{
			var integrationEvent = MessageSerializer.Deserialize<TEvent>(delivery.Body.Span);

			await using var scope = _scopeFactory.CreateAsyncScope();

			scope.ServiceProvider.GetRequiredService<IncomingMessageAccessor>().Current = context;

			var inbox = scope.ServiceProvider.GetService<IInbox>();

			if (inbox is not null && !string.IsNullOrEmpty(context.MessageId) &&
				await inbox.HasProcessedAsync(context, stoppingToken))
			{
				await channel.BasicAckAsync(
					delivery.DeliveryTag,
					multiple: false,
					stoppingToken);

				_logger.LogInformation(
					"Skipped {EventName} {MessageId}: already processed",
					context.EventName,
					context.MessageId);

				return;
			}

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
			activity?.SetStatus(ActivityStatusCode.Error, exception.Message);
			activity?.AddException(exception);

			await HandleFailureAsync(
				channel,
				retryChannel,
				delivery,
				context,
				exception);
		}
	}

	private async Task HandleFailureAsync(
		IChannel channel,
		IChannel retryChannel,
		BasicDeliverEventArgs delivery,
		IncomingMessageContext context,
		Exception exception)
	{
		var delay = _retryPolicy.NextDelay(exception, context.Attempt);

		if (delay is null)
		{
			_logger.LogError(
				exception,
				"Failed to handle {EventName} {MessageId} on attempt {Attempt}. Moving it to the dead-letter queue",
				context.EventName,
				context.MessageId,
				context.Attempt);

			await channel.BasicNackAsync(
				delivery.DeliveryTag,
				multiple: false,
				requeue: false,
				CancellationToken.None);

			return;
		}

		try
		{
			await retryChannel.BasicPublishAsync(
				exchange: string.Empty,
				routingKey: RetryPolicy.RetryQueueName(_queueName, delay.Value),
				mandatory: true,
				basicProperties: RetryProperties(delivery.BasicProperties, context.Attempt + 1),
				body: delivery.Body,
				cancellationToken: CancellationToken.None);

			await channel.BasicAckAsync(
				delivery.DeliveryTag,
				multiple: false,
				CancellationToken.None);

			_logger.LogWarning(
				exception,
				"Failed to handle {EventName} {MessageId} on attempt {Attempt}. Retrying in {Delay}",
				context.EventName,
				context.MessageId,
				context.Attempt,
				delay.Value);
		}
		catch (Exception retryException)
		{
			// The copy may not be stored, so the original must not be lost: give it back to the queue.
			_logger.LogError(
				retryException,
				"Could not schedule a retry of {EventName} {MessageId}. Returning it to {Queue}",
				context.EventName,
				context.MessageId,
				_queueName);

			await channel.BasicNackAsync(
				delivery.DeliveryTag,
				multiple: false,
				requeue: true,
				CancellationToken.None);
		}
	}

	private static string? TraceParentOf(IDictionary<string, object?>? headers)
	{
		if (headers is null || !headers.TryGetValue(MessagingTelemetry.TraceParentHeader, out var value))
			return null;

		return value switch
		{
			byte[] bytes => Encoding.UTF8.GetString(bytes),
			string text => text,
			_ => null
		};
	}

	private static BasicProperties RetryProperties(
		IReadOnlyBasicProperties original,
		int nextAttempt)
	{
		var headers = original.Headers is null
			? new Dictionary<string, object?>()
			: original.Headers
				.Where(header => !RabbitMqHeaders.IsBrokerManaged(header.Key))
				.ToDictionary(header => header.Key, header => header.Value);

		headers[RetryPolicy.AttemptHeader] = nextAttempt;

		return new BasicProperties
		{
			MessageId = original.MessageId,
			Type = original.Type,
			CorrelationId = original.CorrelationId,
			ContentType = original.ContentType,
			Timestamp = original.Timestamp,
			DeliveryMode = DeliveryModes.Persistent,
			Headers = headers
		};
	}
}
