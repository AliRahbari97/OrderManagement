using Accounting.Application.Interfaces;
using Accounting.Domain.Entities.Invoices;
using Accounting.Domain.Services;
using BuildingBlocks.Application.Commands;
using BuildingBlocks.Domain;

namespace Accounting.Application.Invoices.Commands;

public sealed class IssueInvoiceCommandHandler : ICommandHandler<IssueInvoiceCommand>
{
	private readonly IInvoiceRepository _invoiceRepository;
	private readonly IJournalEntryRepository _journalEntryRepository;
	private readonly IInvoiceNumberGenerator _invoiceNumberGenerator;
	private readonly TimeProvider _timeProvider;

	public IssueInvoiceCommandHandler(
		IInvoiceRepository invoiceRepository,
		IJournalEntryRepository journalEntryRepository,
		IInvoiceNumberGenerator invoiceNumberGenerator,
		TimeProvider timeProvider)
	{
		_invoiceRepository = invoiceRepository;
		_journalEntryRepository = journalEntryRepository;
		_invoiceNumberGenerator = invoiceNumberGenerator;
		_timeProvider = timeProvider;
	}

	public async Task Handle(
		IssueInvoiceCommand command,
		CancellationToken cancellationToken = default)
	{
		if (await _invoiceRepository.ExistsForOrderAsync(command.OrderId, cancellationToken))
			return;

		var issuedOnUtc = _timeProvider.GetUtcNow().UtcDateTime;

		var number = await _invoiceNumberGenerator.NextAsync(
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
