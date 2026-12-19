using Accounting.Application.Interfaces;
using Accounting.Domain.Entities.Invoices;
using Accounting.Domain.Entities.Journal;
using Accounting.Domain.ValueObjects;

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

public sealed class FakeInvoiceNumberGenerator : IInvoiceNumberGenerator
{
	private long _next = 1;

	public int Calls { get; private set; }

	public Task<InvoiceNumber> NextAsync(
		int year,
		CancellationToken cancellationToken = default)
	{
		Calls++;

		return Task.FromResult(InvoiceNumber.Create(year, _next++));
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
