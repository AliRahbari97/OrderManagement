namespace OrderManagement.Domain.Events;

public sealed record OrderConfirmedDomainEvent(Guid OrderId) : IDomainEvent;