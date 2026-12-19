using BuildingBlocks.Domain;

namespace Ordering.Domain.Events;

public sealed record OrderCancelledDomainEvent(
	Guid OrderId,
	bool WasConfirmed) : IDomainEvent;
