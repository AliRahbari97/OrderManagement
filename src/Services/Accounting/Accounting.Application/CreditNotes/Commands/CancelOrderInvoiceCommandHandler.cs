using Accounting.Application.Interfaces;
using Accounting.Domain.Entities.Cancellations;
using Accounting.Domain.Entities.CreditNotes;
using Accounting.Domain.Services;
using BuildingBlocks.Application.Commands;
using BuildingBlocks.Application.Persistence;

namespace Accounting.Application.CreditNotes.Commands;

/// <summary>
/// Compensates a cancelled order. An invoiced order gets a credit note and the reversing journal entry;
/// either way the cancellation is recorded, so an <c>OrderConfirmed</c> that arrives later issues no invoice.
/// </summary>
/// <remarks>
/// Like issuing an invoice, this creates several aggregates in one transaction: the credit note, its
/// journal entry and the cancellation record, and it changes the invoice's status. The books must never
/// show one without the others.
/// </remarks>
public sealed class CancelOrderInvoiceCommandHandler : ICommandHandler<CancelOrderInvoiceCommand>
{
	private readonly IOrderCancellationRepository _cancellationRepository;
	private readonly IInvoiceRepository _invoiceRepository;
	private readonly ICreditNoteRepository _creditNoteRepository;
	private readonly IJournalEntryRepository _journalEntryRepository;
	private readonly IDocumentNumberGenerator _numberGenerator;
	private readonly ITransactionLock _orderLock;
	private readonly TimeProvider _timeProvider;

	public CancelOrderInvoiceCommandHandler(
		IOrderCancellationRepository cancellationRepository,
		IInvoiceRepository invoiceRepository,
		ICreditNoteRepository creditNoteRepository,
		IJournalEntryRepository journalEntryRepository,
		IDocumentNumberGenerator numberGenerator,
		ITransactionLock orderLock,
		TimeProvider timeProvider)
	{
		_cancellationRepository = cancellationRepository;
		_invoiceRepository = invoiceRepository;
		_creditNoteRepository = creditNoteRepository;
		_journalEntryRepository = journalEntryRepository;
		_numberGenerator = numberGenerator;
		_orderLock = orderLock;
		_timeProvider = timeProvider;
	}

	public async Task Handle(
		CancelOrderInvoiceCommand command,
		CancellationToken cancellationToken = default)
	{
		// Waits for an invoice of the same order that is being issued right now, so it is seen and credited.
		await _orderLock.AcquireAsync(
			command.OrderId,
			cancellationToken);

		if (await _cancellationRepository.ExistsForOrderAsync(command.OrderId, cancellationToken))
			return;

		var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;
		CreditNote? creditNote = null;

		var invoice = await _invoiceRepository.GetByOrderAsync(
			command.OrderId,
			cancellationToken);

		if (invoice is not null)
		{
			var number = await _numberGenerator.NextCreditNoteNumberAsync(
				nowUtc.Year,
				cancellationToken);

			creditNote = invoice.Cancel(
				number,
				nowUtc);

			await _creditNoteRepository.AddAsync(
				creditNote,
				cancellationToken);

			await _journalEntryRepository.AddAsync(
				SalesPosting.ForCreditNote(creditNote),
				cancellationToken);
		}

		await _cancellationRepository.AddAsync(
			OrderCancellation.Record(
				command.OrderId,
				command.CustomerId,
				creditNote,
				nowUtc),
			cancellationToken);
	}
}
