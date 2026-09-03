namespace OrderManagement.Application.Orders.Commands;

public sealed record AddOrderItemCommand(
	Guid OrderId,
	Guid ProductId,
	decimal UnitPrice,
	int Quantity);