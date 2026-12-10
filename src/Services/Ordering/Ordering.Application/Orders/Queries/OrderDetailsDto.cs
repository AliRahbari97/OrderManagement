namespace Ordering.Application.Orders.Queries;

public sealed record OrderDetailsDto(
	Guid Id,
	Guid CustomerId,
	string Status,
	string Currency,
	AddressDto ShippingAddress,
	string? CouponCode,
	string? DiscountDescription,
	string? RejectionReason,
	decimal Subtotal,
	decimal Discount,
	IReadOnlyList<OrderItemDto> Items)
{
	public decimal Total => Subtotal - Discount;
}

public sealed record AddressDto(
	string Country,
	string City,
	string Street,
	string PostalCode);

public sealed record OrderItemDto(
	Guid ProductId,
	decimal UnitPrice,
	int Quantity)
{
	public decimal Total => UnitPrice * Quantity;
}
