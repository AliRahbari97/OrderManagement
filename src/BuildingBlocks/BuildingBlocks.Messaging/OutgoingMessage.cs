using BuildingBlocks.Contracts;

namespace BuildingBlocks.Messaging;

/// <param name="TraceParent">The trace the event was raised in, so publishing it later continues that trace.</param>
public sealed record OutgoingMessage(
	Guid MessageId,
	string EventName,
	string Payload,
	DateTime OccurredOnUtc,
	string? CorrelationId,
	string? TraceParent = null)
{
	public static OutgoingMessage Create<TEvent>(
		TEvent integrationEvent,
		DateTime occurredOnUtc,
		string? correlationId = null)
		where TEvent : IIntegrationEvent
	{
		return new OutgoingMessage(
			Guid.CreateVersion7(),
			TEvent.EventName,
			MessageSerializer.Serialize(integrationEvent),
			occurredOnUtc,
			correlationId,
			MessagingTelemetry.CurrentTraceParent());
	}
}
