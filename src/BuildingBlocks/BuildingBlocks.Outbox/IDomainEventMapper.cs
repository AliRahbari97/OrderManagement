using BuildingBlocks.Domain;
using BuildingBlocks.Messaging;

namespace BuildingBlocks.Outbox;

public interface IDomainEventMapper
{
	/// <summary>
	/// Translates a domain event raised by <paramref name="source"/> into the integration event to publish,
	/// or returns <c>null</c> when the domain event stays inside the service.
	/// </summary>
	OutgoingMessage? Map(
		IDomainEvent domainEvent,
		IHasDomainEvents source,
		DateTime occurredOnUtc);
}
