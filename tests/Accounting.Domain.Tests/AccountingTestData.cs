using Accounting.Domain.Entities.Invoices;
using Accounting.Domain.ValueObjects;
using BuildingBlocks.Domain;

namespace Accounting.Domain.Tests;

internal static class AccountingTestData
{
	public static readonly DateTime IssuedOn = new(2026, 12, 19, 10, 0, 0, DateTimeKind.Utc);

	public static Money Euros(decimal amount)
	{
		return Money.Create(amount, "EUR");
	}

	public static Invoice IssueInvoice(
		decimal discount = 0m,
		params (decimal UnitPrice, int Quantity)[] lines)
	{
		var drafts = (lines.Length == 0 ? new[] { (500m, 2) } : lines)
			.Select(line => new InvoiceLineDraft(
				Guid.NewGuid(),
				Euros(line.Item1),
				line.Item2))
			.ToList();

		return Invoice.Issue(
			InvoiceNumber.Create(2026, 1),
			Guid.NewGuid(),
			Guid.NewGuid(),
			"EUR",
			drafts,
			Euros(discount),
			IssuedOn);
	}
}
