using Discount.Domain.Entities.Evaluations;
using Discount.Domain.Enums;
using Discount.Domain.Events;
using Discount.Domain.Services;
using static Discount.Domain.Tests.DiscountTestData;

namespace Discount.Domain.Tests;

public class DiscountEvaluationTests
{
	[Fact]
	public void Record_AppliedCoupon_ShouldStoreCouponAndRaiseDiscountApplied()
	{
		var order = Order(200m, "SUMMER10");
		var coupon = CreateCoupon();
		var decision = DiscountCalculator.Decide(order, coupon, 0, [], Now);

		var evaluation = DiscountEvaluation.Record(order, decision, Now);

		Assert.Equal(EvaluationOutcome.Applied, evaluation.Outcome);
		Assert.Equal(order.OrderId, evaluation.OrderId);
		Assert.Equal(Euros(20m), evaluation.Discount);
		Assert.Equal(coupon.Id, evaluation.CouponId);
		Assert.Equal("SUMMER10", evaluation.AppliedCouponCode);
		Assert.Equal("SUMMER10", evaluation.RequestedCouponCode);
		Assert.Null(evaluation.RejectionReason);

		var applied = Assert.IsType<DiscountAppliedDomainEvent>(Assert.Single(evaluation.DomainEvents));
		Assert.Equal(order.OrderId, applied.OrderId);
		Assert.Equal(evaluation.Id, applied.EvaluationId);
	}

	[Fact]
	public void Record_Promotion_ShouldStorePromotion()
	{
		var order = Order(200m);
		var promotion = CreatePromotion();

		var evaluation = DiscountEvaluation.Record(
			order,
			DiscountCalculator.Decide(order, null, 0, [promotion], Now),
			Now);

		Assert.Equal(promotion.Id, evaluation.PromotionId);
		Assert.Null(evaluation.AppliedCouponCode);
	}

	[Fact]
	public void Record_RejectedCoupon_ShouldRaiseCouponRejected()
	{
		var order = Order(couponCode: "UNKNOWN");

		var evaluation = DiscountEvaluation.Record(
			order,
			DiscountCalculator.Decide(order, null, 0, [], Now),
			Now);

		Assert.Equal(EvaluationOutcome.CouponRejected, evaluation.Outcome);
		Assert.Equal("Coupon 'UNKNOWN' does not exist.", evaluation.RejectionReason);

		var rejected = Assert.IsType<CouponRejectedDomainEvent>(Assert.Single(evaluation.DomainEvents));
		Assert.Equal(evaluation.RejectionReason, rejected.Reason);
	}
}
