namespace OrderManagement.Application.Orders.Commands;

public sealed record CancelOrderCommand(Guid OrderId);