using BuildingBlocks.Domain;
using Discount.Domain.Entities.Coupons;
using Discount.Domain.Entities.Promotions;
using Discount.Domain.Services;
using Discount.Domain.ValueObjects;

namespace Discount.Domain.Tests;

internal static class DiscountTestData
{
	public static readonly DateTime Now = new(2026, 12, 19, 10, 0, 0, DateTimeKind.Utc);

	public static readonly ValidityPeriod AlwaysValid = ValidityPeriod.Create(Now.AddDays(-30));

	public static Money Euros(decimal amount)
	{
		return Money.Create(amount, "EUR");
	}

	public static Coupon CreateCoupon(
		string code = "SUMMER10",
		DiscountValue? value = null,
		ValidityPeriod? validity = null,
		Money? minimumOrderAmount = null,
		int? maxRedemptions = null,
		int? maxRedemptionsPerCustomer = null)
	{
		return Coupon.Create(
			CouponCode.Create(code),
			"Summer sale",
			value ?? DiscountValue.Percentage(10m),
			validity ?? AlwaysValid,
			minimumOrderAmount,
			maxRedemptions,
			maxRedemptionsPerCustomer,
			Now.AddDays(-30));
	}

	public static Promotion CreatePromotion(
		DiscountValue? value = null,
		Money? minimumOrderAmount = null,
		ValidityPeriod? validity = null,
		string name = "Winter promotion")
	{
		return Promotion.Create(
			name,
			value ?? DiscountValue.Percentage(5m),
			validity ?? AlwaysValid,
			minimumOrderAmount,
			Now.AddDays(-30));
	}

	public static OrderSnapshot Order(
		decimal subtotal = 200m,
		string? couponCode = null,
		string currency = "EUR")
	{
		return new OrderSnapshot(
			Guid.NewGuid(),
			Guid.NewGuid(),
			Money.Create(subtotal, currency),
			couponCode);
	}
}
