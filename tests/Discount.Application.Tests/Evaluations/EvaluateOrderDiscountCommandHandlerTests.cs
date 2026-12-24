using BuildingBlocks.Domain;
using Discount.Application.Evaluations.Commands;
using Discount.Application.Tests.Fakes;
using Discount.Domain.Enums;
using Discount.Domain.Events;
using static Discount.Application.Tests.TestData;

namespace Discount.Application.Tests.Evaluations;

public class EvaluateOrderDiscountCommandHandlerTests
{
	private readonly FakeDiscountEvaluationRepository _evaluations = new();
	private readonly FakeCouponRepository _coupons = new();
	private readonly FakeCouponRedemptionRepository _redemptions = new();
	private readonly FakePromotionRepository _promotions = new();
	private readonly FakeOrderCancellationRepository _cancellations = new();
	private readonly FakeTransactionLock _orderLock = new();
	private readonly EvaluateOrderDiscountCommandHandler _handler;

	public EvaluateOrderDiscountCommandHandlerTests()
	{
		_handler = new EvaluateOrderDiscountCommandHandler(
			_evaluations,
			_coupons,
			_redemptions,
			_promotions,
			_cancellations,
			_orderLock,
			new FixedTimeProvider(Now));
	}

	[Fact]
	public async Task ValidCoupon_ShouldRedeemItAndRecordAppliedDiscount()
	{
		var coupon = Coupon();
		_coupons.Coupons.Add(coupon);
		var command = Command(couponCode: "summer10");

		await _handler.Handle(command);

		Assert.Equal(1, coupon.RedemptionCount);

		var redemption = Assert.Single(_redemptions.Redemptions);
		Assert.Equal(command.OrderId, redemption.OrderId);
		Assert.Equal(Money.Create(20m, "EUR"), redemption.DiscountAmount);

		var evaluation = Assert.Single(_evaluations.Evaluations);
		Assert.Equal(EvaluationOutcome.Applied, evaluation.Outcome);
		Assert.Equal("SUMMER10", evaluation.AppliedCouponCode);
		Assert.IsType<DiscountAppliedDomainEvent>(Assert.Single(evaluation.DomainEvents));
	}

	[Fact]
	public async Task SameOrderTwice_ShouldEvaluateOnlyOnce()
	{
		var coupon = Coupon();
		_coupons.Coupons.Add(coupon);
		var command = Command(couponCode: "SUMMER10");

		await _handler.Handle(command);
		await _handler.Handle(command);

		Assert.Equal(1, coupon.RedemptionCount);
		Assert.Single(_redemptions.Redemptions);
		Assert.Single(_evaluations.Evaluations);
	}

	[Fact]
	public async Task UnknownCoupon_ShouldRecordRejectionWithoutRedemption()
	{
		await _handler.Handle(Command(couponCode: "NOPE"));

		Assert.Empty(_redemptions.Redemptions);

		var evaluation = Assert.Single(_evaluations.Evaluations);
		Assert.Equal(EvaluationOutcome.CouponRejected, evaluation.Outcome);
		Assert.IsType<CouponRejectedDomainEvent>(Assert.Single(evaluation.DomainEvents));
	}

	[Fact]
	public async Task MalformedCouponCode_ShouldBeRejectedNotThrow()
	{
		await _handler.Handle(Command(couponCode: "not a code!"));

		Assert.Equal(
			"Coupon 'NOT A CODE!' does not exist.",
			Assert.Single(_evaluations.Evaluations).RejectionReason);
	}

	[Fact]
	public async Task CustomerLimit_ShouldCountEarlierRedemptions()
	{
		var coupon = Coupon(maxRedemptionsPerCustomer: 1);
		_coupons.Coupons.Add(coupon);
		var customerId = Guid.NewGuid();

		await _handler.Handle(Command(couponCode: "SUMMER10", customerId: customerId));
		await _handler.Handle(Command(couponCode: "SUMMER10", customerId: customerId));

		Assert.Single(_redemptions.Redemptions);
		Assert.Equal(EvaluationOutcome.CouponRejected, _evaluations.Evaluations[1].Outcome);
	}

	[Fact]
	public async Task WithoutCoupon_ShouldApplyBestPromotion()
	{
		var promotion = Promotion();
		_promotions.Promotions.Add(promotion);

		await _handler.Handle(Command());

		var evaluation = Assert.Single(_evaluations.Evaluations);
		Assert.Equal(promotion.Id, evaluation.PromotionId);
		Assert.Equal(Money.Create(10m, "EUR"), evaluation.Discount);
		Assert.Empty(_redemptions.Redemptions);
	}

	[Fact]
	public async Task NothingApplies_ShouldRecordZeroDiscount()
	{
		await _handler.Handle(Command(subtotal: 20m));

		var evaluation = Assert.Single(_evaluations.Evaluations);
		Assert.Equal(EvaluationOutcome.Applied, evaluation.Outcome);
		Assert.True(evaluation.Discount.IsZero);
	}

	[Fact]
	public async Task PromotionBetterThanCoupon_ShouldNotRedeemCoupon()
	{
		var coupon = Coupon(percentage: 5m);
		_coupons.Coupons.Add(coupon);
		_promotions.Promotions.Add(Promotion(percentage: 20m));

		await _handler.Handle(Command(couponCode: "SUMMER10"));

		Assert.Equal(0, coupon.RedemptionCount);
		Assert.Empty(_redemptions.Redemptions);
		Assert.Null(Assert.Single(_evaluations.Evaluations).AppliedCouponCode);
	}

	[Fact]
	public async Task ShouldTakeTheOrderLockFirst()
	{
		var command = Command();

		await _handler.Handle(command);

		Assert.Equal(command.OrderId, Assert.Single(_orderLock.AcquiredKeys));
	}

	[Fact]
	public async Task OrderAlreadyCancelled_ShouldNotEvaluateOrRedeem()
	{
		var coupon = Coupon();
		_coupons.Coupons.Add(coupon);
		var command = Command(couponCode: "SUMMER10");
		_cancellations.Cancellations.Add(
			Domain.Entities.Cancellations.OrderCancellation.Record(command.OrderId, command.CustomerId, null, Now));

		await _handler.Handle(command);

		Assert.Equal(0, coupon.RedemptionCount);
		Assert.Empty(_redemptions.Redemptions);
		Assert.Empty(_evaluations.Evaluations);
	}

	private static EvaluateOrderDiscountCommand Command(
		decimal subtotal = 200m,
		string? couponCode = null,
		Guid? customerId = null)
	{
		return new EvaluateOrderDiscountCommand(
			Guid.NewGuid(),
			customerId ?? Guid.NewGuid(),
			subtotal,
			"EUR",
			couponCode);
	}
}
