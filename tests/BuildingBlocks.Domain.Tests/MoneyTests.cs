using BuildingBlocks.Domain;

namespace BuildingBlocks.Domain.Tests;

public class MoneyTests
{
	[Fact]
	public void Create_ShouldNormalizeCurrency()
	{
		var money = Money.Create(10m, " eur ");

		Assert.Equal(10m, money.Amount);
		Assert.Equal("EUR", money.Currency);
	}

	[Theory]
	[InlineData("")]
	[InlineData("EU")]
	[InlineData("EURO")]
	public void Create_WithInvalidCurrency_ShouldThrow(string currency)
	{
		Assert.Throws<ArgumentException>(
			() => Money.Create(10m, currency));
	}

	[Fact]
	public void Create_WithNegativeAmount_ShouldThrow()
	{
		Assert.Throws<ArgumentException>(
			() => Money.Create(-1m, "EUR"));
	}

	[Fact]
	public void Equals_ShouldCompareByValue()
	{
		Assert.Equal(
			Money.Create(10m, "EUR"),
			Money.Create(10m, "eur"));

		Assert.NotEqual(
			Money.Create(10m, "EUR"),
			Money.Create(10m, "USD"));
	}

	[Fact]
	public void Add_ShouldSumAmounts()
	{
		var result = Money.Create(10m, "EUR") + Money.Create(5.5m, "EUR");

		Assert.Equal(Money.Create(15.5m, "EUR"), result);
	}

	[Fact]
	public void Add_WithDifferentCurrency_ShouldThrow()
	{
		Assert.Throws<DomainException>(
			() => Money.Create(10m, "EUR") + Money.Create(5m, "USD"));
	}

	[Fact]
	public void Subtract_ShouldReturnDifference()
	{
		var result = Money.Create(10m, "EUR") - Money.Create(4m, "EUR");

		Assert.Equal(Money.Create(6m, "EUR"), result);
	}

	[Fact]
	public void Subtract_BelowZero_ShouldThrow()
	{
		Assert.Throws<DomainException>(
			() => Money.Create(4m, "EUR") - Money.Create(10m, "EUR"));
	}

	[Fact]
	public void Multiply_ShouldMultiplyAmount()
	{
		var result = Money.Create(2.5m, "EUR") * 4;

		Assert.Equal(Money.Create(10m, "EUR"), result);
	}
}
