using Accounting.Domain.Entities.Journal;

namespace Accounting.Application.Interfaces;

public interface IJournalEntryRepository
{
	Task AddAsync(
		JournalEntry journalEntry,
		CancellationToken cancellationToken = default);
}
