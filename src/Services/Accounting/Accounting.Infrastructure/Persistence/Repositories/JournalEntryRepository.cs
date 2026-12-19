using Accounting.Application.Interfaces;
using Accounting.Domain.Entities.Journal;

namespace Accounting.Infrastructure.Persistence.Repositories;

internal sealed class JournalEntryRepository : IJournalEntryRepository
{
	private readonly AccountingDbContext _dbContext;

	public JournalEntryRepository(AccountingDbContext dbContext)
	{
		_dbContext = dbContext;
	}

	public async Task AddAsync(
		JournalEntry journalEntry,
		CancellationToken cancellationToken = default)
	{
		await _dbContext.JournalEntries.AddAsync(
			journalEntry,
			cancellationToken);
	}
}
