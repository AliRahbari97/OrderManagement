using Accounting.Domain.Entities.CreditNotes;

namespace Accounting.Application.Interfaces;

public interface ICreditNoteRepository
{
	Task AddAsync(
		CreditNote creditNote,
		CancellationToken cancellationToken = default);
}
