namespace Accounting.Application.Queries;

public sealed record CreditNoteDto(
	Guid Id,
	string Number,
	Guid InvoiceId,
	string InvoiceNumber,
	Guid OrderId,
	Guid CustomerId,
	string Currency,
	DateTime IssuedOnUtc,
	decimal Subtotal,
	decimal Discount)
{
	public decimal Total => Subtotal - Discount;
}
