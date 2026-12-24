using Accounting.Domain.Entities.Journal;
using Accounting.Domain.Enums;
using Accounting.Domain.Services;
using Accounting.Domain.ValueObjects;
using BuildingBlocks.Domain;
using static Accounting.Domain.Tests.AccountingTestData;

namespace Accounting.Domain.Tests;

public class SalesPostingTests
{
	[Fact]
	public void InvoiceWithDiscount_ShouldPostReceivableDiscountAndRevenue()
	{
		var invoice = IssueInvoice(100m, (500m, 2));

		var entry = SalesPosting.ForIssuedInvoice(invoice);

		Assert.Equal(Euros(900m), AmountOf(entry, LedgerAccount.AccountsReceivable, EntrySide.Debit));
		Assert.Equal(Euros(100m), AmountOf(entry, LedgerAccount.SalesDiscounts, EntrySide.Debit));
		Assert.Equal(Euros(1000m), AmountOf(entry, LedgerAccount.SalesRevenue, EntrySide.Credit));
		Assert.Equal(entry.TotalDebit, entry.TotalCredit);
		Assert.Equal(invoice.Number.Value, entry.Reference);
		Assert.Equal(invoice.IssuedOnUtc, entry.PostedOnUtc);
	}

	[Fact]
	public void InvoiceWithoutDiscount_ShouldNotPostDiscountLine()
	{
		var invoice = IssueInvoice(0m, (300m, 1));

		var entry = SalesPosting.ForIssuedInvoice(invoice);

		Assert.Equal(2, entry.Lines.Count);
		Assert.DoesNotContain(entry.Lines, line => line.AccountCode == LedgerAccount.SalesDiscounts.Code);
	}

	[Fact]
	public void FullyDiscountedInvoice_ShouldNotPostReceivable()
	{
		var invoice = IssueInvoice(300m, (300m, 1));

		var entry = SalesPosting.ForIssuedInvoice(invoice);

		Assert.Equal(2, entry.Lines.Count);
		Assert.DoesNotContain(entry.Lines, line => line.AccountCode == LedgerAccount.AccountsReceivable.Code);
		Assert.Equal(Euros(300m), entry.TotalDebit);
	}

	[Theory]
	[InlineData(100)]
	[InlineData(0)]
	[InlineData(1000)]
	public void CreditNote_ShouldPostTheInvoiceEntryWithSidesSwapped(int discount)
	{
		var invoice = IssueInvoice(discount, (500m, 2));
		var invoiceEntry = SalesPosting.ForIssuedInvoice(invoice);
		var creditNote = invoice.Cancel(CreditNoteNumber.Create(2026, 1), IssuedOn.AddDays(1));

		var reversal = SalesPosting.ForCreditNote(creditNote);

		Assert.Equal("CN-2026-000001", reversal.Reference);
		Assert.Equal(reversal.TotalDebit, reversal.TotalCredit);
		Assert.Equal(
			invoiceEntry.Lines
				.Select(line => (line.AccountCode, Side: line.Side == EntrySide.Debit ? EntrySide.Credit : EntrySide.Debit, line.Amount))
				.OrderBy(line => line.AccountCode),
			reversal.Lines
				.Select(line => (line.AccountCode, line.Side, line.Amount))
				.OrderBy(line => line.AccountCode));
	}

	private static Money AmountOf(
		JournalEntry entry,
		LedgerAccount account,
		EntrySide side)
	{
		return Assert.Single(
			entry.Lines,
			line => line.AccountCode == account.Code && line.Side == side).Amount;
	}
}
