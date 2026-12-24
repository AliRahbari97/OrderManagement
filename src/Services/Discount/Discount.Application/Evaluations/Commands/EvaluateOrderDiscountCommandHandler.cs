using BuildingBlocks.Application.Commands;
using BuildingBlocks.Application.Persistence;
using BuildingBlocks.Domain;
using Discount.Application.Interfaces;
using Discount.Domain.Entities.Coupons;
using Discount.Domain.Entities.Evaluations;
using Discount.Domain.Services;
using Discount.Domain.ValueObjects;

namespace Discount.Application.Evaluations.Commands;

/// <summary>
/// Decides the discount of a placed order, redeems the winning coupon and records the result.
/// The result is published to Ordering through the outbox when the transaction commits.
/// </summary>
/// <remarks>
/// This is the one use case that changes several aggregates in a transaction: the coupon's counter,
/// the new redemption and the evaluation. The counter and the redemption must never disagree, and the
/// evaluation is what makes a redelivered message harmless, so they are saved together on purpose.
/// The order lock makes this wait for a cancellation of the same order that is being handled at the same time.
/// </remarks>
public sealed class EvaluateOrderDiscountCommandHandler : ICommandHandler<EvaluateOrderDiscountCommand>
{
	private readonly IDiscountEvaluationRepository _evaluationRepository;
	private readonly ICouponRepository _couponRepository;
	private readonly ICouponRedemptionRepository _redemptionRepository;
	private readonly IPromotionRepository _promotionRepository;
	private readonly IOrderCancellationRepository _cancellationRepository;
	private readonly ITransactionLock _orderLock;
	private readonly TimeProvider _timeProvider;

	public EvaluateOrderDiscountCommandHandler(
		IDiscountEvaluationRepository evaluationRepository,
		ICouponRepository couponRepository,
		ICouponRedemptionRepository redemptionRepository,
		IPromotionRepository promotionRepository,
		IOrderCancellationRepository cancellationRepository,
		ITransactionLock orderLock,
		TimeProvider timeProvider)
	{
		_evaluationRepository = evaluationRepository;
		_couponRepository = couponRepository;
		_redemptionRepository = redemptionRepository;
		_promotionRepository = promotionRepository;
		_cancellationRepository = cancellationRepository;
		_orderLock = orderLock;
		_timeProvider = timeProvider;
	}

	public async Task Handle(
		EvaluateOrderDiscountCommand command,
		CancellationToken cancellationToken = default)
	{
		await _orderLock.AcquireAsync(
			command.OrderId,
			cancellationToken);

		if (await _evaluationRepository.ExistsForOrderAsync(command.OrderId, cancellationToken))
			return;

		// The cancellation overtook this message: the order is gone, so nothing is redeemed for it.
		if (await _cancellationRepository.ExistsForOrderAsync(command.OrderId, cancellationToken))
			return;

		var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;

		var order = new OrderSnapshot(
			command.OrderId,
			command.CustomerId,
			Money.Create(command.Subtotal, command.Currency),
			command.CouponCode);

		Coupon? coupon = null;
		var customerRedemptions = 0;

		// A code that is not even well formed cannot exist; the calculator rejects it like an unknown code.
		if (CouponCode.TryCreate(order.CouponCode, out var code))
		{
			coupon = await _couponRepository.LockByCodeAsync(code, cancellationToken);

			if (coupon is not null)
				customerRedemptions = await _redemptionRepository.CountRedeemedAsync(
					coupon.Id,
					order.CustomerId,
					cancellationToken);
		}

		var promotions = await _promotionRepository.ListActiveAsync(
			nowUtc,
			cancellationToken);

		var decision = DiscountCalculator.Decide(
			order,
			coupon,
			customerRedemptions,
			promotions,
			nowUtc);

		if (decision.Coupon is not null)
		{
			var redemption = decision.Coupon.Redeem(
				order.OrderId,
				order.CustomerId,
				order.Subtotal,
				customerRedemptions,
				nowUtc);

			await _redemptionRepository.AddAsync(
				redemption,
				cancellationToken);
		}

		await _evaluationRepository.AddAsync(
			DiscountEvaluation.Record(order, decision, nowUtc),
			cancellationToken);
	}
}
