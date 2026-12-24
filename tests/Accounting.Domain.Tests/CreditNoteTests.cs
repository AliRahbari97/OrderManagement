using Accounting.Domain.Entities.Cancellations;
using Accounting.Domain.Enums;
using Accounting.Domain.Events;
using Accounting.Domain.ValueObjects;
using BuildingBlocks.Domain;
using static Accounting.Domain.Tests.AccountingTestData;

namespace Accounting.Domain.Tests;

public class CreditNoteTests
{
	private static readonly DateTime CancelledOn = IssuedOn.AddDays(2);

	[Fact]
	public void Cancel_ShouldIssueCreditNoteForTheFullInvoice()
	{
		var invoice = IssueInvoice(100m, (500m, 2));

		var creditNote = invoice.Cancel(CreditNoteNumber.Create(2026, 1), CancelledOn);

		Assert.Equal(InvoiceStatus.Cancelled, invoice.Status);
		Assert.Equal(CancelledOn, invoice.CancelledOnUtc);
		Assert.Equal("CN-2026-000001", creditNote.Number.Value);
		Assert.Equal(invoice.Id, creditNote.InvoiceId);
		Assert.Equal(invoice.Number, creditNote.InvoiceNumber);
		Assert.Equal(invoice.OrderId, creditNote.OrderId);
		Assert.Equal(invoice.CustomerId, creditNote.CustomerId);
		Assert.Equal(Euros(1000m), creditNote.Subtotal);
		Assert.Equal(Euros(100m), creditNote.Discount);
		Assert.Equal(Euros(900m), creditNote.Total);
		Assert.Equal(CancelledOn, creditNote.IssuedOnUtc);
	}

	[Fact]
	public void Cancel_ShouldRaiseCreditNoteIssued()
	{
		var invoice = IssueInvoice();

		var creditNote = invoice.Cancel(CreditNoteNumber.Create(2026, 7), CancelledOn);

		var issued = Assert.IsType<CreditNoteIssuedDomainEvent>(Assert.Single(creditNote.DomainEvents));
		Assert.Equal("CN-2026-000007", issued.CreditNoteNumber);
		Assert.Equal(invoice.Id, issued.InvoiceId);
	}

	[Fact]
	public void Cancel_Twice_ShouldThrow()
	{
		var invoice = IssueInvoice();
		invoice.Cancel(CreditNoteNumber.Create(2026, 1), CancelledOn);

		Assert.Throws<DomainException>(
			() => invoice.Cancel(CreditNoteNumber.Create(2026, 2), CancelledOn));
	}

	[Fact]
	public void CreditNoteNumber_ShouldUseItsOwnSeries()
	{
		Assert.Equal("CN-2026-000042", CreditNoteNumber.From("CN-2026-000042").Value);
		Assert.Throws<ArgumentException>(() => CreditNoteNumber.From("INV-2026-000042"));
		Assert.Throws<ArgumentException>(() => InvoiceNumber.From("CN-2026-000042"));
		Assert.Throws<ArgumentOutOfRangeException>(() => CreditNoteNumber.Create(2026, 0));
	}

	[Fact]
	public void OrderCancellation_ShouldLinkTheCreditNoteOfTheSameOrder()
	{
		var invoice = IssueInvoice();
		var creditNote = invoice.Cancel(CreditNoteNumber.Create(2026, 1), CancelledOn);

		var cancellation = OrderCancellation.Record(invoice.OrderId, invoice.CustomerId, creditNote, CancelledOn);

		Assert.Equal(creditNote.Id, cancellation.CreditNoteId);
		Assert.Throws<ArgumentException>(
			() => OrderCancellation.Record(Guid.NewGuid(), invoice.CustomerId, creditNote, CancelledOn));
	}
}
