using System.Text;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Exceptions;

namespace BuildingBlocks.Messaging.RabbitMq;

internal sealed class RabbitMqDeadLetterQueues : IDeadLetterQueues
{
	private readonly RabbitMqConnectionProvider _connectionProvider;
	private readonly IReadOnlySet<string> _queues;

	public RabbitMqDeadLetterQueues(
		RabbitMqConnectionProvider connectionProvider,
		IOptions<ConsumerQueueOptions> queues)
	{
		_connectionProvider = connectionProvider;
		_queues = queues.Value.Queues;
	}

	public async Task<IReadOnlyList<DeadLetterQueueInfo>> ListAsync(
		CancellationToken cancellationToken = default)
	{
		var connection = await _connectionProvider.GetConnectionAsync(cancellationToken);
		var result = new List<DeadLetterQueueInfo>();

		foreach (var queue in _queues.Order())
		{
			var deadLetterQueue = RabbitMqTopology.DeadLetterQueueName(queue);

			// A passive declare of a queue that does not exist closes the channel, so each gets its own.
			await using var channel = await connection.CreateChannelAsync(cancellationToken: cancellationToken);

			try
			{
				var declared = await channel.QueueDeclarePassiveAsync(deadLetterQueue, cancellationToken);
				result.Add(new DeadLetterQueueInfo(queue, deadLetterQueue, declared.MessageCount));
			}
			catch (OperationInterruptedException)
			{
				// The consumer has not started yet, so nothing can have been dead-lettered.
				result.Add(new DeadLetterQueueInfo(queue, deadLetterQueue, 0));
			}
		}

		return result;
	}

	public async Task<IReadOnlyList<DeadLetteredMessage>> PeekAsync(
		string queueName,
		int limit,
		CancellationToken cancellationToken = default)
	{
		var deadLetterQueue = DeadLetterQueueOf(queueName);
		var messages = new List<DeadLetteredMessage>();

		// Requeueing would raise each message's delivery count, and a quorum queue drops a message that
		// reaches its delivery limit. So a peeked message is published again to the back of the queue instead.
		await MoveAsync(
			deadLetterQueue,
			deadLetterQueue,
			limit,
			keepAttempts: true,
			message => messages.Add(Describe(message)),
			cancellationToken);

		return messages;
	}

	public Task<int> ReplayAsync(
		string queueName,
		int limit,
		CancellationToken cancellationToken = default)
	{
		return MoveAsync(
			DeadLetterQueueOf(queueName),
			queueName,
			limit,
			keepAttempts: false,
			_ => { },
			cancellationToken);
	}

	private string DeadLetterQueueOf(string queueName)
	{
		return _queues.Contains(queueName)
			? RabbitMqTopology.DeadLetterQueueName(queueName)
			: throw new UnknownQueueException(queueName);
	}

	/// <summary>
	/// Takes up to <paramref name="limit"/> messages from <paramref name="source"/> and publishes each to
	/// <paramref name="target"/> through the default exchange. The original is acknowledged only after RabbitMQ
	/// confirms the copy, so a failure in between can duplicate a message but never lose one.
	/// </summary>
	private async Task<int> MoveAsync(
		string source,
		string target,
		int limit,
		bool keepAttempts,
		Action<BasicGetResult> inspect,
		CancellationToken cancellationToken)
	{
		if (limit < 1)
			throw new ArgumentOutOfRangeException(nameof(limit), "Limit must be at least 1.");

		var connection = await _connectionProvider.GetConnectionAsync(cancellationToken);

		await using var channel = await connection.CreateChannelAsync(
			new CreateChannelOptions(
				publisherConfirmationsEnabled: true,
				publisherConfirmationTrackingEnabled: true),
			cancellationToken);

		// Messages published back onto the source would be taken again; stop at the count seen at the start.
		var available = (await channel.QueueDeclarePassiveAsync(source, cancellationToken)).MessageCount;
		var moved = 0;

		while (moved < Math.Min(limit, available))
		{
			var message = await channel.BasicGetAsync(source, autoAck: false, cancellationToken);

			if (message is null)
				break;

			inspect(message);

			await channel.BasicPublishAsync(
				exchange: string.Empty,
				routingKey: target,
				mandatory: true,
				basicProperties: CopyProperties(message.BasicProperties, keepAttempts),
				body: message.Body,
				cancellationToken: cancellationToken);

			await channel.BasicAckAsync(message.DeliveryTag, multiple: false, cancellationToken);

			moved++;
		}

		return moved;
	}

	private static BasicProperties CopyProperties(
		IReadOnlyBasicProperties original,
		bool keepAttempts)
	{
		var headers = (original.Headers ?? new Dictionary<string, object?>())
			.Where(header => keepAttempts || !RabbitMqHeaders.IsBrokerManaged(header.Key))
			.Where(header => keepAttempts || header.Key != RetryPolicy.AttemptHeader)
			.ToDictionary(header => header.Key, header => header.Value);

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

	private static DeadLetteredMessage Describe(BasicGetResult message)
	{
		var properties = message.BasicProperties;

		return new DeadLetteredMessage(
			properties.MessageId,
			properties.Type,
			properties.CorrelationId,
			RetryPolicy.ReadAttempt(properties.Headers),
			HeaderText(properties.Headers, "x-last-death-reason") ?? HeaderText(properties.Headers, "x-first-death-reason"),
			Encoding.UTF8.GetString(message.Body.Span));
	}

	private static string? HeaderText(
		IDictionary<string, object?>? headers,
		string name)
	{
		if (headers is null || !headers.TryGetValue(name, out var value))
			return null;

		return value switch
		{
			byte[] bytes => Encoding.UTF8.GetString(bytes),
			string text => text,
			_ => value?.ToString()
		};
	}
}
