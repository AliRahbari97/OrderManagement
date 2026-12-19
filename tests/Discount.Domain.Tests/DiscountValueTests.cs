using BuildingBlocks.Domain;
using Discount.Domain.ValueObjects;
using static Discount.Domain.Tests.DiscountTestData;

namespace Discount.Domain.Tests;

public class DiscountValueTests
{
	[Fact]
	public void Percentage_ShouldBeCalculatedFromSubtotal()
	{
		Assert.Equal(Euros(20m), DiscountValue.Percentage(10m).CalculateFor(Euros(200m)));
	}

	[Fact]
	public void Percentage_ShouldRoundToCentsAwayFromZero()
	{
		// 15% of 33.33 = 4.9995
		Assert.Equal(Euros(5.00m), DiscountValue.Percentage(15m).CalculateFor(Euros(33.33m)));
	}

	[Fact]
	public void Percentage_ShouldApplyToAnyCurrency()
	{
		var discount = DiscountValue.Percentage(10m).CalculateFor(Money.Create(50m, "USD"));

		Assert.Equal(Money.Create(5m, "USD"), discount);
	}

	[Theory]
	[InlineData(0)]
	[InlineData(-5)]
	[InlineData(100.01)]
	public void Percentage_OutOfRange_ShouldThrow(decimal percentage)
	{
		Assert.Throws<ArgumentOutOfRangeException>(() => DiscountValue.Percentage(percentage));
	}

	[Fact]
	public void FixedAmount_ShouldNotExceedSubtotal()
	{
		Assert.Equal(Euros(30m), DiscountValue.FixedAmount(Euros(50m)).CalculateFor(Euros(30m)));
	}

	[Fact]
	public void FixedAmount_InOtherCurrency_ShouldThrow()
	{
		var value = DiscountValue.FixedAmount(Euros(10m));

		Assert.False(value.CanApplyTo("USD"));
		Assert.Throws<DomainException>(() => value.CalculateFor(Money.Create(100m, "USD")));
	}

	[Fact]
	public void FixedAmount_OfZero_ShouldThrow()
	{
		Assert.Throws<ArgumentException>(() => DiscountValue.FixedAmount(Euros(0m)));
	}

	[Fact]
	public void ToString_ShouldDescribeTheDiscount()
	{
		Assert.Equal("12.5% off", DiscountValue.Percentage(12.5m).ToString());
		Assert.Equal("10.00 EUR off", DiscountValue.FixedAmount(Euros(10m)).ToString());
	}
}
