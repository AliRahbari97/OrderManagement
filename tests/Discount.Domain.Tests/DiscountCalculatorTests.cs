using Discount.Domain.Entities.Promotions;
using Discount.Domain.Services;
using Discount.Domain.ValueObjects;
using static Discount.Domain.Tests.DiscountTestData;

namespace Discount.Domain.Tests;

public class DiscountCalculatorTests
{
	[Fact]
	public void WithoutCouponOrPromotion_ShouldGiveZeroDiscount()
	{
		var decision = DiscountCalculator.Decide(Order(), null, 0, [], Now);

		Assert.False(decision.IsRejected);
		Assert.Equal(Euros(0m), decision.Amount);
		Assert.Equal(DiscountDecision.NoDiscountDescription, decision.Description);
		Assert.Null(decision.Coupon);
		Assert.Null(decision.Promotion);
	}

	[Fact]
	public void WithoutCoupon_ShouldApplyPromotion()
	{
		var promotion = CreatePromotion();

		var decision = DiscountCalculator.Decide(Order(200m), null, 0, [promotion], Now);

		Assert.Equal(Euros(10m), decision.Amount);
		Assert.Same(promotion, decision.Promotion);
		Assert.Equal("Winter promotion", decision.Description);
	}

	[Fact]
	public void ShouldPickTheLargestPromotion()
	{
		var small = CreatePromotion(DiscountValue.Percentage(5m), name: "Small");
		var large = CreatePromotion(DiscountValue.FixedAmount(Euros(25m)), name: "Large");
		var notApplicable = CreatePromotion(DiscountValue.Percentage(50m), Euros(1000m), name: "Big spenders");

		var decision = DiscountCalculator.Decide(Order(200m), null, 0, [small, large, notApplicable], Now);

		Assert.Same(large, decision.Promotion);
		Assert.Equal(Euros(25m), decision.Amount);
	}

	[Fact]
	public void CouponBetterThanPromotion_ShouldUseCoupon()
	{
		var coupon = CreateCoupon();

		var decision = DiscountCalculator.Decide(Order(200m, "summer10"), coupon, 0, [CreatePromotion()], Now);

		Assert.Same(coupon, decision.Coupon);
		Assert.Null(decision.Promotion);
		Assert.Equal(Euros(20m), decision.Amount);
		Assert.Equal("Summer sale", decision.Description);
	}

	[Fact]
	public void PromotionBetterThanCoupon_ShouldUsePromotionAndNotSpendCoupon()
	{
		var coupon = CreateCoupon();
		var promotion = CreatePromotion(DiscountValue.Percentage(15m));

		var decision = DiscountCalculator.Decide(Order(200m, "SUMMER10"), coupon, 0, [promotion], Now);

		Assert.Null(decision.Coupon);
		Assert.Same(promotion, decision.Promotion);
		Assert.Equal(Euros(30m), decision.Amount);
	}

	[Fact]
	public void TieBetweenCouponAndPromotion_ShouldUsePromotion()
	{
		var coupon = CreateCoupon();
		var promotion = CreatePromotion(DiscountValue.Percentage(10m));

		var decision = DiscountCalculator.Decide(Order(200m, "SUMMER10"), coupon, 0, [promotion], Now);

		Assert.Null(decision.Coupon);
		Assert.Same(promotion, decision.Promotion);
	}

	[Fact]
	public void UnknownCoupon_ShouldReject()
	{
		var decision = DiscountCalculator.Decide(Order(couponCode: "nope"), null, 0, [], Now);

		Assert.True(decision.IsRejected);
		Assert.Equal("Coupon 'NOPE' does not exist.", decision.RejectionReason);
		Assert.Equal(Euros(0m), decision.Amount);
	}

	[Fact]
	public void IneligibleCoupon_ShouldRejectEvenWhenPromotionApplies()
	{
		var coupon = CreateCoupon(minimumOrderAmount: Euros(500m));

		var decision = DiscountCalculator.Decide(Order(200m, "SUMMER10"), coupon, 0, [CreatePromotion()], Now);

		Assert.True(decision.IsRejected);
		Assert.Null(decision.Promotion);
		Assert.Contains("minimum order amount", decision.RejectionReason);
	}

	[Fact]
	public void CustomerRedemptions_ShouldBeChecked()
	{
		var coupon = CreateCoupon(maxRedemptionsPerCustomer: 1);

		var decision = DiscountCalculator.Decide(Order(200m, "SUMMER10"), coupon, 1, [], Now);

		Assert.True(decision.IsRejected);
	}

	[Fact]
	public void CouponNotMatchingOrderCode_ShouldThrow()
	{
		Assert.Throws<ArgumentException>(
			() => DiscountCalculator.Decide(Order(couponCode: "OTHER"), CreateCoupon(), 0, Array.Empty<Promotion>(), Now));
	}
}
