using Accounting.Domain.Entities.CreditNotes;
using Accounting.Domain.Entities.Invoices;
using Accounting.Domain.Entities.Journal;
using Accounting.Domain.ValueObjects;

namespace Accounting.Domain.Services;

public static class SalesPosting
{
	public static JournalEntry ForIssuedInvoice(Invoice invoice)
	{
		ArgumentNullException.ThrowIfNull(invoice);

		var entry = JournalEntry.Create(
			invoice.Number.Value,
			$"Invoice {invoice.Number} for order {invoice.OrderId}",
			invoice.Currency,
			invoice.IssuedOnUtc);

		if (!invoice.Total.IsZero)
			entry.Debit(LedgerAccount.AccountsReceivable, invoice.Total);

		if (!invoice.Discount.IsZero)
			entry.Debit(LedgerAccount.SalesDiscounts, invoice.Discount);

		return entry
			.Credit(LedgerAccount.SalesRevenue, invoice.Subtotal)
			.Build();
	}

	/// <summary>
	/// The reversal of <see cref="ForIssuedInvoice"/>: the same accounts and amounts with debits and credits
	/// swapped, so the invoice and its credit note together leave every account where it was.
	/// </summary>
	public static JournalEntry ForCreditNote(CreditNote creditNote)
	{
		ArgumentNullException.ThrowIfNull(creditNote);

		var entry = JournalEntry.Create(
			creditNote.Number.Value,
			$"Credit note {creditNote.Number} cancelling invoice {creditNote.InvoiceNumber} for order {creditNote.OrderId}",
			creditNote.Currency,
			creditNote.IssuedOnUtc);

		entry.Debit(LedgerAccount.SalesRevenue, creditNote.Subtotal);

		if (!creditNote.Total.IsZero)
			entry.Credit(LedgerAccount.AccountsReceivable, creditNote.Total);

		if (!creditNote.Discount.IsZero)
			entry.Credit(LedgerAccount.SalesDiscounts, creditNote.Discount);

		return entry.Build();
	}
}
