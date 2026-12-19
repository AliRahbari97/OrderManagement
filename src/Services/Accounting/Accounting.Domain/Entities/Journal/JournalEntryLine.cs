using Accounting.Domain.Enums;
using Accounting.Domain.ValueObjects;
using BuildingBlocks.Domain;

namespace Accounting.Domain.Entities.Journal;

public class JournalEntryLine : Entity<Guid>
{
	private JournalEntryLine()
	{
		AccountCode = null!;
		Amount = null!;
	}

	internal JournalEntryLine(
		LedgerAccount account,
		EntrySide side,
		Money amount)
	{
		Id = Guid.CreateVersion7();
		AccountCode = account.Code;
		Side = side;
		Amount = amount;
	}

	public string AccountCode { get; private set; }

	public EntrySide Side { get; private set; }

	public Money Amount { get; private set; }

	public LedgerAccount Account =>
		LedgerAccount.FromCode(AccountCode);
}
