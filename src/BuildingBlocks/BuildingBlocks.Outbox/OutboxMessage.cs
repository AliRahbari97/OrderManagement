using BuildingBlocks.Messaging;

namespace BuildingBlocks.Outbox;

public sealed class OutboxMessage
{
	private const int MaxErrorLength = 2000;

	private OutboxMessage()
	{
		EventName = null!;
		Payload = null!;
	}

	public Guid Id { get; private set; }

	public string EventName { get; private set; }

	public string Payload { get; private set; }

	public string? CorrelationId { get; private set; }

	public string? TraceParent { get; private set; }

	public DateTime OccurredOnUtc { get; private set; }

	public DateTime? ProcessedOnUtc { get; private set; }

	public int Attempts { get; private set; }

	public string? LastError { get; private set; }

	public static OutboxMessage From(OutgoingMessage message)
	{
		return new OutboxMessage
		{
			Id = message.MessageId,
			EventName = message.EventName,
			Payload = message.Payload,
			CorrelationId = message.CorrelationId,
			TraceParent = message.TraceParent,
			OccurredOnUtc = message.OccurredOnUtc
		};
	}

	public OutgoingMessage ToOutgoingMessage()
	{
		return new OutgoingMessage(
			Id,
			EventName,
			Payload,
			OccurredOnUtc,
			CorrelationId,
			TraceParent);
	}

	public void MarkProcessed(DateTime processedOnUtc)
	{
		Attempts++;
		ProcessedOnUtc = processedOnUtc;
		LastError = null;
	}

	public void RecordFailure(string error)
	{
		Attempts++;
		LastError = error.Length > MaxErrorLength
			? error[..MaxErrorLength]
			: error;
	}
}
