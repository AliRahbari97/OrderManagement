namespace Ordering.Application.Orders.Commands;

public sealed record PlaceOrderCommand(
	Guid OrderId,
	string? CouponCode);
