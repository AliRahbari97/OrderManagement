namespace Ordering.Application.Orders.Queries;

public sealed record OrderSummaryDto(
	Guid Id,
	Guid CustomerId,
	string Status,
	string Currency,
	int ItemCount,
	decimal Subtotal,
	decimal Discount)
{
	public decimal Total => Subtotal - Discount;
}
