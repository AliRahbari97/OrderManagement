namespace BuildingBlocks.Messaging;

/// <param name="QueueName">The queue the message was consumed from: it identifies the consumer.</param>
/// <param name="Attempt">1 for the first delivery, 2 for the first retry, and so on.</param>
public sealed record IncomingMessageContext(
	string MessageId,
	string EventName,
	string? CorrelationId,
	bool Redelivered,
	string QueueName = "",
	int Attempt = 1);
