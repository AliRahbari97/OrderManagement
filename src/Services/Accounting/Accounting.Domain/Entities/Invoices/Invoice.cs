using Accounting.Domain.Entities.CreditNotes;
using Accounting.Domain.Enums;
using Accounting.Domain.Events;
using Accounting.Domain.ValueObjects;
using BuildingBlocks.Domain;

namespace Accounting.Domain.Entities.Invoices;

public class Invoice : AggregateRoot<Guid>
{
	private readonly List<InvoiceLine> _lines = new();

	private Invoice()
	{
		Number = null!;
		Currency = null!;
		Discount = null!;
	}

	public InvoiceNumber Number { get; private set; }

	public Guid OrderId { get; private set; }

	public Guid CustomerId { get; private set; }

	public string Currency { get; private set; }

	public Money Discount { get; private set; }

	public InvoiceStatus Status { get; private set; }

	public DateTime IssuedOnUtc { get; private set; }

	public DateTime? CancelledOnUtc { get; private set; }

	public IReadOnlyCollection<InvoiceLine> Lines =>
		_lines.AsReadOnly();

	public Money Subtotal =>
		_lines.Aggregate(
			Money.Zero(Currency),
			(sum, line) => sum + line.Total);

	public Money Total =>
		Subtotal - Discount;

	public static Invoice Issue(
		InvoiceNumber number,
		Guid orderId,
		Guid customerId,
		string currency,
		IReadOnlyCollection<InvoiceLineDraft> lines,
		Money discount,
		DateTime issuedOnUtc)
	{
		ArgumentNullException.ThrowIfNull(number);
		ArgumentNullException.ThrowIfNull(lines);
		ArgumentNullException.ThrowIfNull(discount);

		if (orderId == Guid.Empty)
			throw new ArgumentException(
				"OrderId is required.",
				nameof(orderId));

		if (customerId == Guid.Empty)
			throw new ArgumentException(
				"CustomerId is required.",
				nameof(customerId));

		if (lines.Count == 0)
			throw new DomainException(
				"An invoice must contain at least one line.");

		var invoice = new Invoice
		{
			Id = Guid.CreateVersion7(),
			Number = number,
			OrderId = orderId,
			CustomerId = customerId,
			Currency = Money.Zero(currency).Currency,
			Status = InvoiceStatus.Issued,
			IssuedOnUtc = issuedOnUtc
		};

		foreach (var line in lines)
		{
			if (line.UnitPrice.Currency != invoice.Currency)
				throw new DomainException(
					$"Invoice currency is {invoice.Currency} but a line is priced in {line.UnitPrice.Currency}.");

			invoice._lines.Add(new InvoiceLine(
				line.ProductId,
				line.UnitPrice,
				line.Quantity));
		}

		if (discount.Currency != invoice.Currency)
			throw new DomainException(
				$"Invoice currency is {invoice.Currency} but the discount is in {discount.Currency}.");

		if (discount.IsGreaterThan(invoice.Subtotal))
			throw new DomainException(
				"Discount cannot be greater than the invoice subtotal.");

		invoice.Discount = discount;

		invoice.RaiseDomainEvent(new InvoiceIssuedDomainEvent(
			invoice.Id,
			number.Value,
			orderId));

		return invoice;
	}

	/// <summary>
	/// Cancels the invoice with a credit note for its full amount. The invoice itself is kept unchanged
	/// apart from its status: the credit note is the record of the cancellation.
	/// </summary>
	public CreditNote Cancel(
		CreditNoteNumber creditNoteNumber,
		DateTime cancelledOnUtc)
	{
		ArgumentNullException.ThrowIfNull(creditNoteNumber);

		if (Status == InvoiceStatus.Cancelled)
			throw new DomainException(
				$"Invoice {Number} is already cancelled.");

		Status = InvoiceStatus.Cancelled;
		CancelledOnUtc = cancelledOnUtc;

		return CreditNote.For(
			this,
			creditNoteNumber,
			cancelledOnUtc);
	}
}
