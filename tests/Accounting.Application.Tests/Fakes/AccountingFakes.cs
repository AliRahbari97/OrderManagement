using Accounting.Application.Interfaces;
using Accounting.Domain.Entities.Cancellations;
using Accounting.Domain.Entities.CreditNotes;
using Accounting.Domain.Entities.Invoices;
using Accounting.Domain.Entities.Journal;
using Accounting.Domain.ValueObjects;
using BuildingBlocks.Application.Persistence;

namespace Accounting.Application.Tests.Fakes;

public sealed class FakeInvoiceRepository : IInvoiceRepository
{
	public List<Invoice> Invoices { get; } = new();

	public Task<bool> ExistsForOrderAsync(
		Guid orderId,
		CancellationToken cancellationToken = default)
	{
		return Task.FromResult(Invoices.Any(invoice => invoice.OrderId == orderId));
	}

	public Task<Invoice?> GetByOrderAsync(
		Guid orderId,
		CancellationToken cancellationToken = default)
	{
		return Task.FromResult(Invoices.SingleOrDefault(invoice => invoice.OrderId == orderId));
	}

	public Task AddAsync(
		Invoice invoice,
		CancellationToken cancellationToken = default)
	{
		Invoices.Add(invoice);

		return Task.CompletedTask;
	}
}

public sealed class FakeJournalEntryRepository : IJournalEntryRepository
{
	public List<JournalEntry> Entries { get; } = new();

	public Task AddAsync(
		JournalEntry journalEntry,
		CancellationToken cancellationToken = default)
	{
		Entries.Add(journalEntry);

		return Task.CompletedTask;
	}
}

public sealed class FakeDocumentNumberGenerator : IDocumentNumberGenerator
{
	private long _nextInvoice = 1;
	private long _nextCreditNote = 1;

	public int Calls { get; private set; }

	public Task<InvoiceNumber> NextInvoiceNumberAsync(
		int year,
		CancellationToken cancellationToken = default)
	{
		Calls++;

		return Task.FromResult(InvoiceNumber.Create(year, _nextInvoice++));
	}

	public Task<CreditNoteNumber> NextCreditNoteNumberAsync(
		int year,
		CancellationToken cancellationToken = default)
	{
		Calls++;

		return Task.FromResult(CreditNoteNumber.Create(year, _nextCreditNote++));
	}
}

public sealed class FakeCreditNoteRepository : ICreditNoteRepository
{
	public List<CreditNote> CreditNotes { get; } = new();

	public Task AddAsync(
		CreditNote creditNote,
		CancellationToken cancellationToken = default)
	{
		CreditNotes.Add(creditNote);

		return Task.CompletedTask;
	}
}

public sealed class FakeOrderCancellationRepository : IOrderCancellationRepository
{
	public List<OrderCancellation> Cancellations { get; } = new();

	public Task<bool> ExistsForOrderAsync(
		Guid orderId,
		CancellationToken cancellationToken = default)
	{
		return Task.FromResult(Cancellations.Any(cancellation => cancellation.OrderId == orderId));
	}

	public Task AddAsync(
		OrderCancellation cancellation,
		CancellationToken cancellationToken = default)
	{
		Cancellations.Add(cancellation);

		return Task.CompletedTask;
	}
}

public sealed class FakeTransactionLock : ITransactionLock
{
	public List<Guid> AcquiredKeys { get; } = new();

	public Task AcquireAsync(
		Guid key,
		CancellationToken cancellationToken = default)
	{
		AcquiredKeys.Add(key);

		return Task.CompletedTask;
	}
}

public sealed class FixedTimeProvider : TimeProvider
{
	private readonly DateTimeOffset _now;

	public FixedTimeProvider(DateTimeOffset now)
	{
		_now = now;
	}

	public override DateTimeOffset GetUtcNow()
	{
		return _now;
	}
}
