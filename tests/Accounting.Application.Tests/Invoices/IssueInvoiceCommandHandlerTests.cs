using Accounting.Application.Invoices.Commands;
using Accounting.Application.Tests.Fakes;
using Accounting.Domain.ValueObjects;
using BuildingBlocks.Domain;

namespace Accounting.Application.Tests.Invoices;

public class IssueInvoiceCommandHandlerTests
{
	private readonly FakeInvoiceRepository _invoices = new();
	private readonly FakeJournalEntryRepository _journal = new();
	private readonly FakeDocumentNumberGenerator _numbers = new();
	private readonly FakeOrderCancellationRepository _cancellations = new();
	private readonly FakeTransactionLock _orderLock = new();
	private readonly IssueInvoiceCommandHandler _handler;

	public IssueInvoiceCommandHandlerTests()
	{
		_handler = new IssueInvoiceCommandHandler(
			_invoices,
			_journal,
			_numbers,
			_cancellations,
			_orderLock,
			new FixedTimeProvider(new DateTimeOffset(2026, 12, 19, 10, 0, 0, TimeSpan.Zero)));
	}

	[Fact]
	public async Task Handle_ShouldIssueInvoiceAndPostBalancedEntry()
	{
		var command = NewCommand(discount: 100m, expectedTotal: 900m);

		await _handler.Handle(command);

		var invoice = Assert.Single(_invoices.Invoices);
		var entry = Assert.Single(_journal.Entries);

		Assert.Equal("INV-2026-000001", invoice.Number.Value);
		Assert.Equal(command.OrderId, invoice.OrderId);
		Assert.Equal(Money.Create(900m, "EUR"), invoice.Total);
		Assert.Equal(invoice.Number.Value, entry.Reference);
		Assert.Equal(Money.Create(1000m, "EUR"), entry.TotalDebit);
		Assert.Equal(entry.TotalDebit, entry.TotalCredit);
	}

	[Fact]
	public async Task Handle_SameOrderTwice_ShouldIssueOnlyOneInvoice()
	{
		var command = NewCommand(discount: 0m, expectedTotal: 1000m);

		await _handler.Handle(command);
		await _handler.Handle(command);

		Assert.Single(_invoices.Invoices);
		Assert.Single(_journal.Entries);
		Assert.Equal(1, _numbers.Calls);
	}

	[Fact]
	public async Task Handle_WhenTotalDoesNotMatch_ShouldThrowAndPostNothing()
	{
		var command = NewCommand(discount: 100m, expectedTotal: 950m);

		await Assert.ThrowsAsync<InvoiceTotalMismatchException>(
			() => _handler.Handle(command));

		Assert.Empty(_invoices.Invoices);
		Assert.Empty(_journal.Entries);
	}

	[Fact]
	public async Task Handle_ShouldNumberInvoicesSequentially()
	{
		await _handler.Handle(NewCommand(0m, 1000m));
		await _handler.Handle(NewCommand(0m, 1000m));

		Assert.Equal(
			new[] { InvoiceNumber.Create(2026, 1), InvoiceNumber.Create(2026, 2) },
			_invoices.Invoices.Select(invoice => invoice.Number));
	}

	[Fact]
	public async Task Handle_ShouldTakeTheOrderLockFirst()
	{
		var command = NewCommand(0m, 1000m);

		await _handler.Handle(command);

		Assert.Equal(command.OrderId, Assert.Single(_orderLock.AcquiredKeys));
	}

	[Fact]
	public async Task Handle_ForAnOrderAlreadyCancelled_ShouldIssueNothing()
	{
		var command = NewCommand(0m, 1000m);
		_cancellations.Cancellations.Add(
			Domain.Entities.Cancellations.OrderCancellation.Record(command.OrderId, command.CustomerId, null, DateTime.UtcNow));

		await _handler.Handle(command);

		Assert.Empty(_invoices.Invoices);
		Assert.Empty(_journal.Entries);
		Assert.Equal(0, _numbers.Calls);
	}

	private static IssueInvoiceCommand NewCommand(
		decimal discount,
		decimal expectedTotal)
	{
		return new IssueInvoiceCommand(
			Guid.NewGuid(),
			Guid.NewGuid(),
			"EUR",
			[
				new IssueInvoiceLine(Guid.NewGuid(), 250m, 2),
				new IssueInvoiceLine(Guid.NewGuid(), 500m, 1)
			],
			discount,
			expectedTotal);
	}
}
