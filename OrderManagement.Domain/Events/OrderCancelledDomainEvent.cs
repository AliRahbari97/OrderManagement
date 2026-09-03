namespace OrderManagement.Domain.Events;

public sealed record OrderCancelledDomainEvent(Guid OrderId) : IDomainEvent;