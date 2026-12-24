namespace BuildingBlocks.Messaging;

/// <summary>
/// Inspects and replays the messages a service's consumers gave up on. Only the service's own queues can be
/// reached. Replaying is safe because every handler is idempotent.
/// </summary>
public interface IDeadLetterQueues
{
	Task<IReadOnlyList<DeadLetterQueueInfo>> ListAsync(
		CancellationToken cancellationToken = default);

	/// <summary>Returns up to <paramref name="limit"/> messages without removing them. They move to the back of the queue.</summary>
	Task<IReadOnlyList<DeadLetteredMessage>> PeekAsync(
		string queueName,
		int limit,
		CancellationToken cancellationToken = default);

	/// <summary>Moves up to <paramref name="limit"/> messages back to their queue with a fresh attempt count.</summary>
	Task<int> ReplayAsync(
		string queueName,
		int limit,
		CancellationToken cancellationToken = default);
}

public sealed record DeadLetterQueueInfo(
	string QueueName,
	string DeadLetterQueueName,
	uint MessageCount);

/// <param name="Reason">Why RabbitMQ moved it, for example <c>rejected</c> or <c>delivery_limit</c>.</param>
public sealed record DeadLetteredMessage(
	string? MessageId,
	string? EventName,
	string? CorrelationId,
	int Attempts,
	string? Reason,
	string Payload);

public sealed class UnknownQueueException : Exception
{
	public UnknownQueueException(string queueName)
		: base($"Queue '{queueName}' is not consumed by this service.")
	{
	}
}
