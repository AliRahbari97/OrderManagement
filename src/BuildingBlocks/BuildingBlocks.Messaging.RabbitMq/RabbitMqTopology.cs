using RabbitMQ.Client;

namespace BuildingBlocks.Messaging.RabbitMq;

internal static class RabbitMqTopology
{
	public static async Task DeclareExchangesAsync(
		IChannel channel,
		RabbitMqOptions options,
		CancellationToken cancellationToken)
	{
		await channel.ExchangeDeclareAsync(
			options.Exchange,
			ExchangeType.Topic,
			durable: true,
			autoDelete: false,
			cancellationToken: cancellationToken);

		await channel.ExchangeDeclareAsync(
			options.DeadLetterExchange,
			ExchangeType.Direct,
			durable: true,
			autoDelete: false,
			cancellationToken: cancellationToken);
	}

	public static async Task DeclareConsumerQueueAsync(
		IChannel channel,
		RabbitMqOptions options,
		string queueName,
		string routingKey,
		IReadOnlyList<TimeSpan> retryDelays,
		CancellationToken cancellationToken)
	{
		await DeclareExchangesAsync(
			channel,
			options,
			cancellationToken);

		var deadLetterQueueName = DeadLetterQueueName(queueName);

		await channel.QueueDeclareAsync(
			deadLetterQueueName,
			durable: true,
			exclusive: false,
			autoDelete: false,
			arguments: QuorumQueueArguments(),
			cancellationToken: cancellationToken);

		await channel.QueueBindAsync(
			deadLetterQueueName,
			options.DeadLetterExchange,
			queueName,
			cancellationToken: cancellationToken);

		var arguments = QuorumQueueArguments();
		arguments["x-dead-letter-exchange"] = options.DeadLetterExchange;
		arguments["x-dead-letter-routing-key"] = queueName;

		await channel.QueueDeclareAsync(
			queueName,
			durable: true,
			exclusive: false,
			autoDelete: false,
			arguments: arguments,
			cancellationToken: cancellationToken);

		await channel.QueueBindAsync(
			queueName,
			options.Exchange,
			routingKey,
			cancellationToken: cancellationToken);

		foreach (var delay in retryDelays.Distinct())
			await DeclareRetryQueueAsync(
				channel,
				queueName,
				delay,
				cancellationToken);
	}

	/// <summary>
	/// A queue nobody consumes. Its messages expire after <paramref name="delay"/> and are dead-lettered through
	/// the default exchange straight back to <paramref name="queueName"/>. One queue per delay keeps expiry in
	/// order: every message in it waits the same time, so none is stuck behind a longer wait.
	/// </summary>
	private static async Task DeclareRetryQueueAsync(
		IChannel channel,
		string queueName,
		TimeSpan delay,
		CancellationToken cancellationToken)
	{
		var arguments = QuorumQueueArguments();
		arguments["x-message-ttl"] = (long)delay.TotalMilliseconds;
		arguments["x-dead-letter-exchange"] = string.Empty;
		arguments["x-dead-letter-routing-key"] = queueName;

		// Quorum queues only guarantee that an expired message is moved, not dropped, with this strategy.
		arguments["x-dead-letter-strategy"] = "at-least-once";
		arguments["x-overflow"] = "reject-publish";

		await channel.QueueDeclareAsync(
			RetryPolicy.RetryQueueName(queueName, delay),
			durable: true,
			exclusive: false,
			autoDelete: false,
			arguments: arguments,
			cancellationToken: cancellationToken);
	}

	public static string DeadLetterQueueName(string queueName)
	{
		return $"{queueName}.dead-letter";
	}

	private static Dictionary<string, object?> QuorumQueueArguments()
	{
		return new Dictionary<string, object?>
		{
			["x-queue-type"] = "quorum"
		};
	}
}
