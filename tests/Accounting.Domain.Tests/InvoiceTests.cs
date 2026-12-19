using Accounting.Domain.Entities.Invoices;
using Accounting.Domain.Enums;
using Accounting.Domain.Events;
using Accounting.Domain.ValueObjects;
using BuildingBlocks.Domain;
using static Accounting.Domain.Tests.AccountingTestData;

namespace Accounting.Domain.Tests;

public class InvoiceTests
{
	[Fact]
	public void Issue_ShouldCalculateTotalsFromLines()
	{
		var invoice = IssueInvoice(100m, (500m, 1), (250m, 2));

		Assert.Equal(InvoiceStatus.Issued, invoice.Status);
		Assert.Equal(2, invoice.Lines.Count);
		Assert.Equal(Euros(1000m), invoice.Subtotal);
		Assert.Equal(Euros(100m), invoice.Discount);
		Assert.Equal(Euros(900m), invoice.Total);
	}

	[Fact]
	public void Issue_ShouldRaiseInvoiceIssuedDomainEvent()
	{
		var invoice = IssueInvoice();

		var issued = Assert.IsType<InvoiceIssuedDomainEvent>(
			Assert.Single(invoice.DomainEvents));

		Assert.Equal(invoice.Id, issued.InvoiceId);
		Assert.Equal("INV-2026-000001", issued.InvoiceNumber);
		Assert.Equal(invoice.OrderId, issued.OrderId);
	}

	[Fact]
	public void Issue_WithoutLines_ShouldThrow()
	{
		Assert.Throws<DomainException>(
			() => Invoice.Issue(
				InvoiceNumber.Create(2026, 1),
				Guid.NewGuid(),
				Guid.NewGuid(),
				"EUR",
				[],
				Euros(0m),
				IssuedOn));
	}

	[Fact]
	public void Issue_WithDiscountAboveSubtotal_ShouldThrow()
	{
		Assert.Throws<DomainException>(
			() => IssueInvoice(1500m, (500m, 2)));
	}

	[Fact]
	public void Issue_WithLineInOtherCurrency_ShouldThrow()
	{
		Assert.Throws<DomainException>(
			() => Invoice.Issue(
				InvoiceNumber.Create(2026, 1),
				Guid.NewGuid(),
				Guid.NewGuid(),
				"EUR",
				[new InvoiceLineDraft(Guid.NewGuid(), Money.Create(10m, "USD"), 1)],
				Euros(0m),
				IssuedOn));
	}

	[Fact]
	public void Issue_WithEmptyOrderId_ShouldThrow()
	{
		Assert.Throws<ArgumentException>(
			() => Invoice.Issue(
				InvoiceNumber.Create(2026, 1),
				Guid.Empty,
				Guid.NewGuid(),
				"EUR",
				[new InvoiceLineDraft(Guid.NewGuid(), Euros(10m), 1)],
				Euros(0m),
				IssuedOn));
	}
}
