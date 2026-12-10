namespace Ordering.Application.Orders.Commands;

public sealed record AddOrderItemCommand(
	Guid OrderId,
	Guid ProductId,
	decimal UnitPrice,
	string Currency,
	int Quantity);
