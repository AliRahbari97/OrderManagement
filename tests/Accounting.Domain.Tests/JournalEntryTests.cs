using Accounting.Domain.Entities.Journal;
using Accounting.Domain.Enums;
using Accounting.Domain.ValueObjects;
using BuildingBlocks.Domain;
using static Accounting.Domain.Tests.AccountingTestData;

namespace Accounting.Domain.Tests;

public class JournalEntryTests
{
	[Fact]
	public void Build_BalancedEntry_ShouldSucceed()
	{
		var entry = NewEntry()
			.Debit(LedgerAccount.AccountsReceivable, Euros(900m))
			.Debit(LedgerAccount.SalesDiscounts, Euros(100m))
			.Credit(LedgerAccount.SalesRevenue, Euros(1000m))
			.Build();

		Assert.Equal(3, entry.Lines.Count);
		Assert.Equal(Euros(1000m), entry.TotalDebit);
		Assert.Equal(Euros(1000m), entry.TotalCredit);
		Assert.Equal("INV-2026-000001", entry.Reference);
	}

	[Fact]
	public void Build_UnbalancedEntry_ShouldThrow()
	{
		var builder = NewEntry()
			.Debit(LedgerAccount.AccountsReceivable, Euros(900m))
			.Credit(LedgerAccount.SalesRevenue, Euros(1000m));

		var exception = Assert.Throws<DomainException>(() => builder.Build());

		Assert.Contains("not balanced", exception.Message);
	}

	[Fact]
	public void Build_WithOnlyDebits_ShouldThrow()
	{
		var builder = NewEntry()
			.Debit(LedgerAccount.AccountsReceivable, Euros(100m));

		Assert.Throws<DomainException>(() => builder.Build());
	}

	[Fact]
	public void Debit_WithZeroAmount_ShouldThrow()
	{
		Assert.Throws<DomainException>(
			() => NewEntry().Debit(LedgerAccount.AccountsReceivable, Euros(0m)));
	}

	[Fact]
	public void Credit_InOtherCurrency_ShouldThrow()
	{
		Assert.Throws<DomainException>(
			() => NewEntry().Credit(LedgerAccount.SalesRevenue, Money.Create(10m, "USD")));
	}

	[Fact]
	public void Lines_ShouldResolveTheirLedgerAccount()
	{
		var entry = NewEntry()
			.Debit(LedgerAccount.AccountsReceivable, Euros(50m))
			.Credit(LedgerAccount.SalesRevenue, Euros(50m))
			.Build();

		var credit = Assert.Single(entry.Lines, line => line.Side == EntrySide.Credit);

		Assert.Same(LedgerAccount.SalesRevenue, credit.Account);
	}

	private static JournalEntry.Builder NewEntry()
	{
		return JournalEntry.Create(
			"INV-2026-000001",
			"Test entry",
			"EUR",
			IssuedOn);
	}
}
