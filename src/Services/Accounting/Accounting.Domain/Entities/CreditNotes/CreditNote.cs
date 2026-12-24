using Accounting.Domain.Entities.Invoices;
using Accounting.Domain.Events;
using Accounting.Domain.ValueObjects;
using BuildingBlocks.Domain;

namespace Accounting.Domain.Entities.CreditNotes;

/// <summary>
/// Cancels an invoice in full. Financial records are never changed or deleted, so a cancellation is a
/// new document that takes the invoice's amounts back. Partial refunds are out of scope.
/// </summary>
public class CreditNote : AggregateRoot<Guid>
{
	private CreditNote()
	{
		Number = null!;
		InvoiceNumber = null!;
		Currency = null!;
		Subtotal = null!;
		Discount = null!;
	}

	public CreditNoteNumber Number { get; private set; }

	public Guid InvoiceId { get; private set; }

	public InvoiceNumber InvoiceNumber { get; private set; }

	public Guid OrderId { get; private set; }

	public Guid CustomerId { get; private set; }

	public string Currency { get; private set; }

	public Money Subtotal { get; private set; }

	public Money Discount { get; private set; }

	public DateTime IssuedOnUtc { get; private set; }

	public Money Total =>
		Subtotal - Discount;

	internal static CreditNote For(
		Invoice invoice,
		CreditNoteNumber number,
		DateTime issuedOnUtc)
	{
		var creditNote = new CreditNote
		{
			Id = Guid.CreateVersion7(),
			Number = number,
			InvoiceId = invoice.Id,
			InvoiceNumber = invoice.Number,
			OrderId = invoice.OrderId,
			CustomerId = invoice.CustomerId,
			Currency = invoice.Currency,
			Subtotal = invoice.Subtotal,
			Discount = invoice.Discount,
			IssuedOnUtc = issuedOnUtc
		};

		creditNote.RaiseDomainEvent(new CreditNoteIssuedDomainEvent(
			creditNote.Id,
			number.Value,
			invoice.Id,
			invoice.OrderId));

		return creditNote;
	}
}
