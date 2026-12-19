namespace Discount.Application.Evaluations.Commands;

public sealed record EvaluateOrderDiscountCommand(
	Guid OrderId,
	Guid CustomerId,
	decimal Subtotal,
	string Currency,
	string? CouponCode);
