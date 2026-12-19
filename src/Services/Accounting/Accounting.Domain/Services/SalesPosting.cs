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
}
