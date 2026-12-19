using BuildingBlocks.Domain;
using Discount.Application.Coupons.Commands;
using Discount.Application.Exceptions;
using Discount.Application.Promotions.Commands;
using Discount.Application.Tests.Fakes;
using Discount.Domain.Enums;
using static Discount.Application.Tests.TestData;

namespace Discount.Application.Tests.Coupons;

public class CouponCommandHandlerTests
{
	private readonly FakeCouponRepository _coupons = new();
	private readonly FixedTimeProvider _timeProvider = new(Now);

	[Fact]
	public async Task CreateCoupon_ShouldStoreNormalizedCouponStartingNow()
	{
		var id = await new CreateCouponCommandHandler(_coupons, _timeProvider).Handle(
			new CreateCouponCommand(
				"welcome5",
				"Welcome gift",
				DiscountType.FixedAmount,
				5m,
				"eur",
				null,
				null,
				20m,
				100,
				1));

		var coupon = Assert.Single(_coupons.Coupons);
		Assert.Equal(id, coupon.Id);
		Assert.Equal("WELCOME5", coupon.Code.Value);
		Assert.Equal("EUR", coupon.Value.Currency);
		Assert.Equal(Money.Create(20m, "EUR"), coupon.MinimumOrderAmount);
		Assert.Equal(Now, coupon.Validity.StartsOnUtc);
		Assert.Null(coupon.Validity.EndsOnUtc);
	}

	[Fact]
	public async Task CreateCoupon_WithExistingCode_ShouldThrow()
	{
		_coupons.Coupons.Add(Coupon("SUMMER10"));

		await Assert.ThrowsAsync<CouponCodeAlreadyExistsException>(
			() => new CreateCouponCommandHandler(_coupons, _timeProvider).Handle(
				new CreateCouponCommand("summer10", "Again", DiscountType.Percentage, 10m, null, null, null, null, null, null)));
	}

	[Fact]
	public async Task CreateCoupon_FixedAmountWithoutCurrency_ShouldThrow()
	{
		await Assert.ThrowsAsync<ArgumentException>(
			() => new CreateCouponCommandHandler(_coupons, _timeProvider).Handle(
				new CreateCouponCommand("FIXED5", "Fixed", DiscountType.FixedAmount, 5m, null, null, null, null, null, null)));
	}

	[Fact]
	public async Task DeactivateAndActivate_ShouldChangeStatus()
	{
		var coupon = Coupon();
		_coupons.Coupons.Add(coupon);

		await new DeactivateCouponCommandHandler(_coupons).Handle(new DeactivateCouponCommand(coupon.Id));
		Assert.False(coupon.IsActive);

		await new ActivateCouponCommandHandler(_coupons).Handle(new ActivateCouponCommand(coupon.Id));
		Assert.True(coupon.IsActive);
	}

	[Fact]
	public async Task DeactivateUnknownCoupon_ShouldThrowNotFound()
	{
		await Assert.ThrowsAsync<CouponNotFoundException>(
			() => new DeactivateCouponCommandHandler(_coupons).Handle(new DeactivateCouponCommand(Guid.NewGuid())));
	}

	[Fact]
	public async Task CreatePromotion_ShouldStorePromotion()
	{
		var promotions = new FakePromotionRepository();

		await new CreatePromotionCommandHandler(promotions, _timeProvider).Handle(
			new CreatePromotionCommand(
				"Big basket",
				DiscountType.Percentage,
				10m,
				"EUR",
				Now.AddDays(1),
				Now.AddDays(10),
				100m));

		var promotion = Assert.Single(promotions.Promotions);
		Assert.Equal("Big basket", promotion.Name);
		Assert.Equal(Money.Create(100m, "EUR"), promotion.MinimumOrderAmount);
		Assert.False(promotion.AppliesTo(Money.Create(500m, "EUR"), Now));
	}
}
