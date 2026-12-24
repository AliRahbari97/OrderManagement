using Accounting.Application.Interfaces;
using Accounting.Domain.Entities.Invoices;
using Accounting.Domain.Services;
using BuildingBlocks.Application.Commands;
using BuildingBlocks.Application.Persistence;
using BuildingBlocks.Domain;

namespace Accounting.Application.Invoices.Commands;

public sealed class IssueInvoiceCommandHandler : ICommandHandler<IssueInvoiceCommand>
{
	private readonly IInvoiceRepository _invoiceRepository;
	private readonly IJournalEntryRepository _journalEntryRepository;
	private readonly IDocumentNumberGenerator _numberGenerator;
	private readonly IOrderCancellationRepository _cancellationRepository;
	private readonly ITransactionLock _orderLock;
	private readonly TimeProvider _timeProvider;

	public IssueInvoiceCommandHandler(
		IInvoiceRepository invoiceRepository,
		IJournalEntryRepository journalEntryRepository,
		IDocumentNumberGenerator numberGenerator,
		IOrderCancellationRepository cancellationRepository,
		ITransactionLock orderLock,
		TimeProvider timeProvider)
	{
		_invoiceRepository = invoiceRepository;
		_journalEntryRepository = journalEntryRepository;
		_numberGenerator = numberGenerator;
		_cancellationRepository = cancellationRepository;
		_orderLock = orderLock;
		_timeProvider = timeProvider;
	}

	public async Task Handle(
		IssueInvoiceCommand command,
		CancellationToken cancellationToken = default)
	{
		// Waits for a cancellation of the same order that is being handled right now.
		await _orderLock.AcquireAsync(
			command.OrderId,
			cancellationToken);

		if (await _invoiceRepository.ExistsForOrderAsync(command.OrderId, cancellationToken))
			return;

		// The cancellation overtook the confirmation: the order is gone, so it is never invoiced.
		if (await _cancellationRepository.ExistsForOrderAsync(command.OrderId, cancellationToken))
			return;

		var issuedOnUtc = _timeProvider.GetUtcNow().UtcDateTime;

		var number = await _numberGenerator.NextInvoiceNumberAsync(
			issuedOnUtc.Year,
			cancellationToken);

		var lines = command.Lines
			.Select(line => new InvoiceLineDraft(
				line.ProductId,
				Money.Create(line.UnitPrice, command.Currency),
				line.Quantity))
			.ToList();

		var invoice = Invoice.Issue(
			number,
			command.OrderId,
			command.CustomerId,
			command.Currency,
			lines,
			Money.Create(command.Discount, command.Currency),
			issuedOnUtc);

		if (invoice.Total.Amount != command.ExpectedTotal)
			throw new InvoiceTotalMismatchException(
				command.OrderId,
				command.ExpectedTotal,
				invoice.Total.Amount);

		var journalEntry = SalesPosting.ForIssuedInvoice(invoice);

		await _invoiceRepository.AddAsync(
			invoice,
			cancellationToken);

		await _journalEntryRepository.AddAsync(
			journalEntry,
			cancellationToken);
	}
}
