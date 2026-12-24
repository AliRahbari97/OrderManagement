using Accounting.Domain.ValueObjects;

namespace Accounting.Application.Interfaces;

/// <summary>
/// Hands out document numbers without gaps, per series and year. Must be called inside the transaction
/// that saves the document, so a failed save gives the number back.
/// </summary>
public interface IDocumentNumberGenerator
{
	Task<InvoiceNumber> NextInvoiceNumberAsync(
		int year,
		CancellationToken cancellationToken = default);

	Task<CreditNoteNumber> NextCreditNoteNumberAsync(
		int year,
		CancellationToken cancellationToken = default);
}
