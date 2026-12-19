using Accounting.Domain.ValueObjects;

namespace Accounting.Domain.Tests;

public class LedgerAccountTests
{
	[Fact]
	public void FromCode_ShouldReturnKnownAccount()
	{
		Assert.Same(
			LedgerAccount.SalesRevenue,
			LedgerAccount.FromCode("4000"));
	}

	[Fact]
	public void FromCode_WithUnknownCode_ShouldThrow()
	{
		Assert.Throws<ArgumentException>(
			() => LedgerAccount.FromCode("9999"));
	}

	[Fact]
	public void All_ShouldContainTheChartOfAccounts()
	{
		Assert.Equal(
			new[] { "1100", "4000", "4100" },
			LedgerAccount.All.Select(account => account.Code).Order());
	}
}
