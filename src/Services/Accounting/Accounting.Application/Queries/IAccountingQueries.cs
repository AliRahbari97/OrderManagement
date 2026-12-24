using BuildingBlocks.Application.Queries;

namespace Accounting.Application.Queries;

public interface IAccountingQueries
{
	Task<InvoiceDto?> GetInvoiceAsync(
		Guid invoiceId,
		CancellationToken cancellationToken = default);

	Task<InvoiceDto?> GetInvoiceByOrderAsync(
		Guid orderId,
		CancellationToken cancellationToken = default);

	Task<PagedResult<InvoiceSummaryDto>> ListInvoicesAsync(
		Guid? customerId,
		PageRequest page,
		CancellationToken cancellationToken = default);

	Task<CreditNoteDto?> GetCreditNoteAsync(
		Guid creditNoteId,
		CancellationToken cancellationToken = default);

	Task<CreditNoteDto?> GetCreditNoteByOrderAsync(
		Guid orderId,
		CancellationToken cancellationToken = default);

	Task<PagedResult<CreditNoteDto>> ListCreditNotesAsync(
		Guid? customerId,
		PageRequest page,
		CancellationToken cancellationToken = default);

	Task<PagedResult<JournalEntryDto>> ListJournalEntriesAsync(
		PageRequest page,
		CancellationToken cancellationToken = default);

	Task<TrialBalanceDto> GetTrialBalanceAsync(
		CancellationToken cancellationToken = default);
}
