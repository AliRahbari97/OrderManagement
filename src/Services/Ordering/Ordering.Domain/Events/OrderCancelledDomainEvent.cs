namespace Ordering.Domain.Events;

public sealed record OrderCancelledDomainEvent(Guid OrderId) : IDomainEvent;