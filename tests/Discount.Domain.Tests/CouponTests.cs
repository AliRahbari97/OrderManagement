using BuildingBlocks.Domain;
using Discount.Domain.Enums;
using Discount.Domain.ValueObjects;
using static Discount.Domain.Tests.DiscountTestData;

namespace Discount.Domain.Tests;

public class CouponTests
{
	[Fact]
	public void Create_ShouldBeActiveWithoutRedemptions()
	{
		var coupon = CreateCoupon();

		Assert.True(coupon.IsActive);
		Assert.Equal(0, coupon.RedemptionCount);
		Assert.Equal("SUMMER10", coupon.Code.Value);
	}

	[Fact]
	public void Create_WithPerCustomerLimitAboveGlobalLimit_ShouldThrow()
	{
		Assert.Throws<DomainException>(
			() => CreateCoupon(maxRedemptions: 1, maxRedemptionsPerCustomer: 2));
	}

	[Fact]
	public void Create_WithMinimumInOtherCurrencyThanFixedAmount_ShouldThrow()
	{
		Assert.Throws<DomainException>(
			() => CreateCoupon(
				value: DiscountValue.FixedAmount(Euros(10m)),
				minimumOrderAmount: Money.Create(50m, "USD")));
	}

	[Fact]
	public void CheckEligibility_WhenAllRulesPass_ShouldBeEligible()
	{
		Assert.True(CreateCoupon().CheckEligibility(Euros(100m), 0, Now).IsEligible);
	}

	[Fact]
	public void CheckEligibility_WhenInactive_ShouldReject()
	{
		var coupon = CreateCoupon();
		coupon.Deactivate();

		AssertRejected(coupon.CheckEligibility(Euros(100m), 0, Now), "is not active");
	}

	[Fact]
	public void CheckEligibility_BeforeStart_ShouldReject()
	{
		var coupon = CreateCoupon(validity: ValidityPeriod.Create(Now.AddDays(1)));

		AssertRejected(coupon.CheckEligibility(Euros(100m), 0, Now), "is not valid yet");
	}

	[Fact]
	public void CheckEligibility_AfterEnd_ShouldReject()
	{
		var coupon = CreateCoupon(validity: ValidityPeriod.Create(Now.AddDays(-10), Now));

		AssertRejected(coupon.CheckEligibility(Euros(100m), 0, Now), "has expired");
	}

	[Fact]
	public void CheckEligibility_BelowMinimumOrderAmount_ShouldReject()
	{
		var coupon = CreateCoupon(minimumOrderAmount: Euros(150m));

		AssertRejected(
			coupon.CheckEligibility(Euros(149.99m), 0, Now),
			"requires a minimum order amount of 150.00 EUR");

		Assert.True(coupon.CheckEligibility(Euros(150m), 0, Now).IsEligible);
	}

	[Fact]
	public void CheckEligibility_ForOrderInOtherCurrency_ShouldReject()
	{
		var coupon = CreateCoupon(value: DiscountValue.FixedAmount(Euros(10m)));

		AssertRejected(
			coupon.CheckEligibility(Money.Create(100m, "USD"), 0, Now),
			"cannot be used for USD orders");
	}

	[Fact]
	public void CheckEligibility_WhenGlobalLimitReached_ShouldReject()
	{
		var coupon = CreateCoupon(maxRedemptions: 1);
		coupon.Redeem(Guid.NewGuid(), Guid.NewGuid(), Euros(100m), 0, Now);

		AssertRejected(coupon.CheckEligibility(Euros(100m), 0, Now), "has reached its redemption limit");
	}

	[Fact]
	public void CheckEligibility_WhenCustomerLimitReached_ShouldReject()
	{
		var coupon = CreateCoupon(maxRedemptionsPerCustomer: 2);

		Assert.True(coupon.CheckEligibility(Euros(100m), 1, Now).IsEligible);
		AssertRejected(
			coupon.CheckEligibility(Euros(100m), 2, Now),
			"has already been used the maximum number of times by this customer");
	}

	[Fact]
	public void Redeem_ShouldCountRedemptionAndReturnIt()
	{
		var coupon = CreateCoupon();
		var orderId = Guid.NewGuid();
		var customerId = Guid.NewGuid();

		var redemption = coupon.Redeem(orderId, customerId, Euros(200m), 0, Now);

		Assert.Equal(1, coupon.RedemptionCount);
		Assert.Equal(coupon.Id, redemption.CouponId);
		Assert.Equal(orderId, redemption.OrderId);
		Assert.Equal(customerId, redemption.CustomerId);
		Assert.Equal(Euros(20m), redemption.DiscountAmount);
		Assert.Equal(RedemptionStatus.Redeemed, redemption.Status);
		Assert.Equal(Now, redemption.RedeemedOnUtc);
	}

	[Fact]
	public void Redeem_WhenNotEligible_ShouldThrowAndNotCount()
	{
		var coupon = CreateCoupon();
		coupon.Deactivate();

		Assert.Throws<DomainException>(
			() => coupon.Redeem(Guid.NewGuid(), Guid.NewGuid(), Euros(100m), 0, Now));

		Assert.Equal(0, coupon.RedemptionCount);
	}

	[Fact]
	public void Activate_ShouldMakeDeactivatedCouponUsableAgain()
	{
		var coupon = CreateCoupon();
		coupon.Deactivate();
		coupon.Activate();

		Assert.True(coupon.CheckEligibility(Euros(100m), 0, Now).IsEligible);
	}

	[Fact]
	public void ReleaseRedemption_ShouldGiveTheUseBack()
	{
		var coupon = CreateCoupon(maxRedemptions: 1);
		var redemption = coupon.Redeem(Guid.NewGuid(), Guid.NewGuid(), Euros(100m), 0, Now);

		coupon.ReleaseRedemption(redemption, Now.AddHours(1));

		Assert.Equal(0, coupon.RedemptionCount);
		Assert.Equal(RedemptionStatus.Released, redemption.Status);
		Assert.Equal(Now.AddHours(1), redemption.ReleasedOnUtc);
		Assert.True(coupon.CheckEligibility(Euros(100m), 0, Now).IsEligible);
	}

	[Fact]
	public void ReleaseRedemption_Twice_ShouldOnlyCountOnce()
	{
		var coupon = CreateCoupon();
		var kept = coupon.Redeem(Guid.NewGuid(), Guid.NewGuid(), Euros(100m), 0, Now);
		var released = coupon.Redeem(Guid.NewGuid(), Guid.NewGuid(), Euros(100m), 0, Now);

		coupon.ReleaseRedemption(released, Now);
		coupon.ReleaseRedemption(released, Now);

		Assert.Equal(1, coupon.RedemptionCount);
		Assert.Equal(RedemptionStatus.Redeemed, kept.Status);
	}

	[Fact]
	public void ReleaseRedemption_OfAnotherCoupon_ShouldThrow()
	{
		var redemption = CreateCoupon("OTHER").Redeem(Guid.NewGuid(), Guid.NewGuid(), Euros(100m), 0, Now);

		Assert.Throws<ArgumentException>(() => CreateCoupon().ReleaseRedemption(redemption, Now));
	}

	private static void AssertRejected(
		Discount.Domain.Entities.Coupons.CouponEligibility eligibility,
		string expectedReason)
	{
		Assert.False(eligibility.IsEligible);
		Assert.Equal($"Coupon 'SUMMER10' {expectedReason}.", eligibility.RejectionReason);
	}
}
