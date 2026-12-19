using BuildingBlocks.Domain;

namespace Ordering.Domain.Events;

public sealed record OrderRejectedDomainEvent(
	Guid OrderId,
	string Reason) : IDomainEvent;
