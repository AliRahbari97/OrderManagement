namespace BuildingBlocks.Messaging;

public sealed record IncomingMessageContext(
	string MessageId,
	string EventName,
	string? CorrelationId,
	bool Redelivered);
