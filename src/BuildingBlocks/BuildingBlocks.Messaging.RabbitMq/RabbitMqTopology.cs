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
		CancellationToken cancellationToken)
	{
		await DeclareExchangesAsync(
			channel,
			options,
			cancellationToken);

		var deadLetterQueueName = $"{queueName}.dead-letter";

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
	}

	private static Dictionary<string, object?> QuorumQueueArguments()
	{
		return new Dictionary<string, object?>
		{
			["x-queue-type"] = "quorum"
		};
	}
}
