using BuildingBlocks.Domain;

namespace Ordering.Domain.Events;

public sealed record OrderConfirmedDomainEvent(Guid OrderId) : IDomainEvent;