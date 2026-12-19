using BuildingBlocks.Domain;
using Discount.Domain.ValueObjects;
using static Discount.Domain.Tests.DiscountTestData;

namespace Discount.Domain.Tests;

public class PromotionTests
{
	[Fact]
	public void AppliesTo_ActivePromotionWithinPeriod_ShouldBeTrue()
	{
		Assert.True(CreatePromotion().AppliesTo(Euros(10m), Now));
	}

	[Fact]
	public void AppliesTo_BelowMinimum_ShouldBeFalse()
	{
		var promotion = CreatePromotion(minimumOrderAmount: Euros(100m));

		Assert.False(promotion.AppliesTo(Euros(99m), Now));
		Assert.True(promotion.AppliesTo(Euros(100m), Now));
	}

	[Fact]
	public void AppliesTo_WhenInactive_ShouldBeFalse()
	{
		var promotion = CreatePromotion();
		promotion.Deactivate();

		Assert.False(promotion.AppliesTo(Euros(100m), Now));
	}

	[Fact]
	public void AppliesTo_OutsidePeriod_ShouldBeFalse()
	{
		var promotion = CreatePromotion(validity: ValidityPeriod.Create(Now.AddDays(1)));

		Assert.False(promotion.AppliesTo(Euros(100m), Now));
	}

	[Fact]
	public void AppliesTo_OtherCurrencyThanMinimum_ShouldBeFalse()
	{
		var promotion = CreatePromotion(minimumOrderAmount: Euros(10m));

		Assert.False(promotion.AppliesTo(Money.Create(100m, "USD"), Now));
	}

	[Fact]
	public void Create_WithoutName_ShouldThrow()
	{
		Assert.Throws<ArgumentException>(() => CreatePromotion(name: " "));
	}
}
