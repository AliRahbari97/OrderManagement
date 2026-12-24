namespace BuildingBlocks.Messaging.RabbitMq;

/// <summary>The queues this service consumes, filled in as consumers are registered.</summary>
internal sealed class ConsumerQueueOptions
{
	public HashSet<string> Queues { get; } = new(StringComparer.Ordinal);
}
