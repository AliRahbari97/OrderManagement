using Discount.Domain.Entities.Coupons;
using Discount.Domain.Entities.Promotions;

namespace Discount.Domain.Services;

/// <summary>
/// Picks the discount for a placed order.
/// <list type="bullet">
/// <item>A coupon that was entered but cannot be used rejects the order, even if a promotion would apply.</item>
/// <item>Coupons and promotions do not stack: the single largest discount wins.</item>
/// <item>On a tie a promotion wins, so a coupon with limited uses is not spent for nothing.</item>
/// <item>When nothing applies, the order gets a zero discount.</item>
/// </list>
/// </summary>
public static class DiscountCalculator
{
	public static DiscountDecision Decide(
		OrderSnapshot order,
		Coupon? coupon,
		int customerRedemptionsOfCoupon,
		IEnumerable<Promotion> activePromotions,
		DateTime nowUtc)
	{
		ArgumentNullException.ThrowIfNull(order);
		ArgumentNullException.ThrowIfNull(activePromotions);

		if (coupon is not null && coupon.Code.Value != order.CouponCode)
			throw new ArgumentException(
				"The coupon does not match the code entered on the order.",
				nameof(coupon));

		DiscountDecision? best = null;

		foreach (var promotion in activePromotions)
		{
			if (!promotion.AppliesTo(order.Subtotal, nowUtc))
				continue;

			var amount = promotion.CalculateDiscount(order.Subtotal);

			if (!amount.IsZero && (best is null || amount.IsGreaterThan(best.Amount)))
				best = DiscountDecision.FromPromotion(promotion, amount);
		}

		if (order.CouponCode is not null)
		{
			if (coupon is null)
				return DiscountDecision.Rejected(
					order.Currency,
					$"Coupon '{order.CouponCode}' does not exist.");

			var eligibility = coupon.CheckEligibility(
				order.Subtotal,
				customerRedemptionsOfCoupon,
				nowUtc);

			if (!eligibility.IsEligible)
				return DiscountDecision.Rejected(
					order.Currency,
					eligibility.RejectionReason!);

			var amount = coupon.CalculateDiscount(order.Subtotal);

			if (!amount.IsZero && (best is null || amount.IsGreaterThan(best.Amount)))
				best = DiscountDecision.FromCoupon(coupon, amount);
		}

		return best ?? DiscountDecision.NoDiscount(order.Currency);
	}
}
