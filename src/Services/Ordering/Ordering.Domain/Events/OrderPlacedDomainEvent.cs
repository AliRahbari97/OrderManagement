using BuildingBlocks.Domain;

namespace Ordering.Domain.Events;

public sealed record OrderPlacedDomainEvent(Guid OrderId) : IDomainEvent;
