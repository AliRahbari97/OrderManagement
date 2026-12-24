using Accounting.Application.Interfaces;
using Accounting.Domain.Entities.CreditNotes;

namespace Accounting.Infrastructure.Persistence.Repositories;

internal sealed class CreditNoteRepository : ICreditNoteRepository
{
	private readonly AccountingDbContext _dbContext;

	public CreditNoteRepository(AccountingDbContext dbContext)
	{
		_dbContext = dbContext;
	}

	public async Task AddAsync(
		CreditNote creditNote,
		CancellationToken cancellationToken = default)
	{
		await _dbContext.CreditNotes.AddAsync(
			creditNote,
			cancellationToken);
	}
}
