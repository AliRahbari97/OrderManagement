using System.Diagnostics;
using System.Text;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace BuildingBlocks.Messaging.RabbitMq;

internal sealed class RabbitMqEventBus : IEventBus, IAsyncDisposable
{
	private readonly RabbitMqConnectionProvider _connectionProvider;
	private readonly RabbitMqOptions _options;
	private readonly SemaphoreSlim _lock = new(1, 1);
	private IChannel? _channel;

	public RabbitMqEventBus(
		RabbitMqConnectionProvider connectionProvider,
		IOptions<RabbitMqOptions> options)
	{
		_connectionProvider = connectionProvider;
		_options = options.Value;
	}

	public async Task PublishAsync(
		OutgoingMessage message,
		CancellationToken cancellationToken = default)
	{
		// Continues the trace the event was raised in, even when the outbox publishes it much later.
		using var activity = MessagingTelemetry.Source.StartActivity(
			$"{message.EventName} publish",
			ActivityKind.Producer,
			MessagingTelemetry.ParentFrom(message.TraceParent));

		activity?.SetTag("messaging.system", "rabbitmq");
		activity?.SetTag("messaging.operation.type", "send");
		activity?.SetTag("messaging.destination.name", _options.Exchange);
		activity?.SetTag("messaging.rabbitmq.destination.routing_key", message.EventName);
		activity?.SetTag("messaging.message.id", message.MessageId.ToString());

		var traceParent = activity?.Id ?? message.TraceParent;

		await _lock.WaitAsync(cancellationToken);

		try
		{
			var channel = await GetChannelAsync(cancellationToken);

			var properties = new BasicProperties
			{
				MessageId = message.MessageId.ToString(),
				Type = message.EventName,
				ContentType = "application/json",
				DeliveryMode = DeliveryModes.Persistent,
				CorrelationId = message.CorrelationId,
				Timestamp = new AmqpTimestamp(new DateTimeOffset(message.OccurredOnUtc).ToUnixTimeSeconds()),
				Headers = traceParent is null
					? null
					: new Dictionary<string, object?> { [MessagingTelemetry.TraceParentHeader] = traceParent }
			};

			await channel.BasicPublishAsync(
				_options.Exchange,
				message.EventName,
				mandatory: false,
				basicProperties: properties,
				body: Encoding.UTF8.GetBytes(message.Payload),
				cancellationToken: cancellationToken);
		}
		catch (Exception exception)
		{
			activity?.SetStatus(ActivityStatusCode.Error, exception.Message);

			await ResetChannelAsync();

			throw;
		}
		finally
		{
			_lock.Release();
		}
	}

	public async ValueTask DisposeAsync()
	{
		await ResetChannelAsync();

		_lock.Dispose();
	}

	private async Task<IChannel> GetChannelAsync(CancellationToken cancellationToken)
	{
		if (_channel is { IsOpen: true })
			return _channel;

		await ResetChannelAsync();

		var connection = await _connectionProvider.GetConnectionAsync(cancellationToken);

		var channel = await connection.CreateChannelAsync(
			new CreateChannelOptions(
				publisherConfirmationsEnabled: true,
				publisherConfirmationTrackingEnabled: true),
			cancellationToken);

		await RabbitMqTopology.DeclareExchangesAsync(
			channel,
			_options,
			cancellationToken);

		_channel = channel;

		return channel;
	}

	private async Task ResetChannelAsync()
	{
		if (_channel is null)
			return;

		try
		{
			await _channel.DisposeAsync();
		}
		catch
		{
		}

		_channel = null;
	}
}
