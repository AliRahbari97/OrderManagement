using BuildingBlocks.Domain;
using Discount.Domain.Entities.Coupons;
using Discount.Domain.Entities.Promotions;
using Discount.Domain.ValueObjects;

namespace Discount.Application.Tests;

internal static class TestData
{
	public static readonly DateTime Now = new(2026, 12, 19, 10, 0, 0, DateTimeKind.Utc);

	public static Coupon Coupon(
		string code = "SUMMER10",
		decimal percentage = 10m,
		int? maxRedemptions = null,
		int? maxRedemptionsPerCustomer = null)
	{
		return Domain.Entities.Coupons.Coupon.Create(
			CouponCode.Create(code),
			"Summer sale",
			DiscountValue.Percentage(percentage),
			ValidityPeriod.Create(Now.AddDays(-1)),
			null,
			maxRedemptions,
			maxRedemptionsPerCustomer,
			Now.AddDays(-1));
	}

	public static Promotion Promotion(decimal percentage = 5m)
	{
		return Domain.Entities.Promotions.Promotion.Create(
			"Winter promotion",
			DiscountValue.Percentage(percentage),
			ValidityPeriod.Create(Now.AddDays(-1)),
			Money.Create(50m, "EUR"),
			Now.AddDays(-1));
	}
}
