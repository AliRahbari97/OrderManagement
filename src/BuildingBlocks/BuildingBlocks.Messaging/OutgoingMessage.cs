using BuildingBlocks.Contracts;

namespace BuildingBlocks.Messaging;

public sealed record OutgoingMessage(
	Guid MessageId,
	string EventName,
	string Payload,
	DateTime OccurredOnUtc,
	string? CorrelationId)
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
			correlationId);
	}
}
