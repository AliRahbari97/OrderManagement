namespace Ordering.Application.Orders.Commands;

public sealed record ApplyOrderDiscountCommand(
	Guid OrderId,
	decimal Amount,
	string Currency,
	string? CouponCode,
	string Description);
