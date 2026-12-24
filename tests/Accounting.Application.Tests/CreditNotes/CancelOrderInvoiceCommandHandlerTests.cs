using Accounting.Application.CreditNotes.Commands;
using Accounting.Application.CreditNotes.IntegrationEvents;
using Accounting.Application.Invoices.Commands;
using Accounting.Application.Tests.Fakes;
using Accounting.Domain.Enums;
using BuildingBlocks.Application.Commands;
using BuildingBlocks.Contracts.Ordering;
using BuildingBlocks.Domain;
using BuildingBlocks.Messaging;

namespace Accounting.Application.Tests.CreditNotes;

public class CancelOrderInvoiceCommandHandlerTests
{
	private readonly FakeInvoiceRepository _invoices = new();
	private readonly FakeJournalEntryRepository _journal = new();
	private readonly FakeCreditNoteRepository _creditNotes = new();
	private readonly FakeOrderCancellationRepository _cancellations = new();
	private readonly FakeDocumentNumberGenerator _numbers = new();
	private readonly FakeTransactionLock _orderLock = new();
	private readonly FixedTimeProvider _timeProvider = new(new DateTimeOffset(2026, 12, 24, 10, 0, 0, TimeSpan.Zero));

	[Fact]
	public async Task InvoicedOrder_ShouldGetCreditNoteAndReversingEntry()
	{
		var (orderId, customerId) = await IssueInvoice(subtotal: 1000m, discount: 100m);

		await Cancel(orderId, customerId);

		var invoice = Assert.Single(_invoices.Invoices);
		Assert.Equal(InvoiceStatus.Cancelled, invoice.Status);

		var creditNote = Assert.Single(_creditNotes.CreditNotes);
		Assert.Equal("CN-2026-000001", creditNote.Number.Value);
		Assert.Equal(Money.Create(900m, "EUR"), creditNote.Total);

		Assert.Equal(2, _journal.Entries.Count);
		var reversal = _journal.Entries[1];
		Assert.Equal(creditNote.Number.Value, reversal.Reference);
		Assert.Equal(Money.Create(1000m, "EUR"), reversal.TotalDebit);

		Assert.Equal(creditNote.Id, Assert.Single(_cancellations.Cancellations).CreditNoteId);
	}

	[Fact]
	public async Task InvoiceAndCreditNote_ShouldLeaveEveryAccountAtZero()
	{
		var (orderId, customerId) = await IssueInvoice(subtotal: 1000m, discount: 250m);

		await Cancel(orderId, customerId);

		var balances = _journal.Entries
			.SelectMany(entry => entry.Lines)
			.GroupBy(line => line.AccountCode)
			.Select(group => group.Sum(line => line.Side == EntrySide.Debit ? line.Amount.Amount : -line.Amount.Amount));

		Assert.All(balances, balance => Assert.Equal(0m, balance));
	}

	[Fact]
	public async Task OrderNeverInvoiced_ShouldOnlyRecordTheCancellation()
	{
		await Cancel(Guid.NewGuid(), Guid.NewGuid());

		Assert.Null(Assert.Single(_cancellations.Cancellations).CreditNoteId);
		Assert.Empty(_creditNotes.CreditNotes);
		Assert.Empty(_journal.Entries);
		Assert.Equal(0, _numbers.Calls);
	}

	[Fact]
	public async Task CancellationBeforeConfirmation_ShouldPreventTheInvoice()
	{
		var command = InvoiceCommand(Guid.NewGuid(), 1000m, 0m);

		await Cancel(command.OrderId, command.CustomerId);
		await IssueHandler().Handle(command);

		Assert.Empty(_invoices.Invoices);
		Assert.Empty(_journal.Entries);
	}

	[Fact]
	public async Task SameCancellationTwice_ShouldIssueOneCreditNote()
	{
		var (orderId, customerId) = await IssueInvoice(subtotal: 500m, discount: 0m);

		await Cancel(orderId, customerId);
		await Cancel(orderId, customerId);

		Assert.Single(_creditNotes.CreditNotes);
		Assert.Single(_cancellations.Cancellations);
		Assert.Equal(2, _journal.Entries.Count);
	}

	[Fact]
	public async Task ShouldTakeTheOrderLock()
	{
		var orderId = Guid.NewGuid();

		await Cancel(orderId, Guid.NewGuid());

		Assert.Equal(orderId, Assert.Single(_orderLock.AcquiredKeys));
	}

	[Fact]
	public async Task OrderCancelledHandler_ShouldSendTheCommand()
	{
		var commandHandler = new CapturingHandler();
		var cancelled = new OrderCancelledV1(Guid.NewGuid(), Guid.NewGuid(), WasConfirmed: true);

		await new OrderCancelledHandler(commandHandler).HandleAsync(
			cancelled,
			new IncomingMessageContext("message-1", OrderCancelledV1.EventName, null, false));

		Assert.Equal(new CancelOrderInvoiceCommand(cancelled.OrderId, cancelled.CustomerId), commandHandler.Received);
	}

	private async Task<(Guid OrderId, Guid CustomerId)> IssueInvoice(decimal subtotal, decimal discount)
	{
		var command = InvoiceCommand(Guid.NewGuid(), subtotal, discount);

		await IssueHandler().Handle(command);

		return (command.OrderId, command.CustomerId);
	}

	private IssueInvoiceCommandHandler IssueHandler()
	{
		return new IssueInvoiceCommandHandler(
			_invoices,
			_journal,
			_numbers,
			_cancellations,
			_orderLock,
			_timeProvider);
	}

	private Task Cancel(Guid orderId, Guid customerId)
	{
		return new CancelOrderInvoiceCommandHandler(
				_cancellations,
				_invoices,
				_creditNotes,
				_journal,
				_numbers,
				_orderLock,
				_timeProvider)
			.Handle(new CancelOrderInvoiceCommand(orderId, customerId));
	}

	private static IssueInvoiceCommand InvoiceCommand(Guid orderId, decimal subtotal, decimal discount)
	{
		return new IssueInvoiceCommand(
			orderId,
			Guid.NewGuid(),
			"EUR",
			[new IssueInvoiceLine(Guid.NewGuid(), subtotal, 1)],
			discount,
			subtotal - discount);
	}

	private sealed class CapturingHandler : ICommandHandler<CancelOrderInvoiceCommand>
	{
		public CancelOrderInvoiceCommand? Received { get; private set; }

		public Task Handle(CancelOrderInvoiceCommand command, CancellationToken cancellationToken = default)
		{
			Received = command;

			return Task.CompletedTask;
		}
	}
}
