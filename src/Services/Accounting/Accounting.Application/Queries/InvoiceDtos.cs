namespace Accounting.Application.Queries;

public sealed record InvoiceDto(
	Guid Id,
	string Number,
	Guid OrderId,
	Guid CustomerId,
	string Status,
	string Currency,
	DateTime IssuedOnUtc,
	decimal Subtotal,
	decimal Discount,
	IReadOnlyList<InvoiceLineDto> Lines)
{
	public decimal Total => Subtotal - Discount;
}

public sealed record InvoiceLineDto(
	Guid ProductId,
	decimal UnitPrice,
	int Quantity)
{
	public decimal Total => UnitPrice * Quantity;
}

public sealed record InvoiceSummaryDto(
	Guid Id,
	string Number,
	Guid OrderId,
	Guid CustomerId,
	string Status,
	string Currency,
	DateTime IssuedOnUtc,
	decimal Subtotal,
	decimal Discount)
{
	public decimal Total => Subtotal - Discount;
}
