using BuildingBlocks.Application.Commands;
using BuildingBlocks.Application.Persistence;
using Discount.Application.Interfaces;
using Discount.Domain.Entities.Cancellations;
using Discount.Domain.Enums;

namespace Discount.Application.Cancellations.Commands;

/// <summary>
/// Compensates a cancelled order: gives its coupon redemption back and records the cancellation,
/// so an <c>OrderPlaced</c> that arrives later is ignored.
/// </summary>
public sealed class RecordOrderCancellationCommandHandler : ICommandHandler<RecordOrderCancellationCommand>
{
	private readonly IOrderCancellationRepository _cancellationRepository;
	private readonly ICouponRedemptionRepository _redemptionRepository;
	private readonly ICouponRepository _couponRepository;
	private readonly ITransactionLock _orderLock;
	private readonly TimeProvider _timeProvider;

	public RecordOrderCancellationCommandHandler(
		IOrderCancellationRepository cancellationRepository,
		ICouponRedemptionRepository redemptionRepository,
		ICouponRepository couponRepository,
		ITransactionLock orderLock,
		TimeProvider timeProvider)
	{
		_cancellationRepository = cancellationRepository;
		_redemptionRepository = redemptionRepository;
		_couponRepository = couponRepository;
		_orderLock = orderLock;
		_timeProvider = timeProvider;
	}

	public async Task Handle(
		RecordOrderCancellationCommand command,
		CancellationToken cancellationToken = default)
	{
		// Waits for an evaluation of the same order that is running right now, so its redemption is seen.
		await _orderLock.AcquireAsync(
			command.OrderId,
			cancellationToken);

		if (await _cancellationRepository.ExistsForOrderAsync(command.OrderId, cancellationToken))
			return;

		var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;

		var redemption = await _redemptionRepository.GetByOrderAsync(
			command.OrderId,
			cancellationToken);

		if (redemption is { Status: RedemptionStatus.Redeemed })
		{
			var coupon = await _couponRepository.LockByIdAsync(redemption.CouponId, cancellationToken)
				?? throw new InvalidOperationException(
					$"Coupon '{redemption.CouponId}' of redemption '{redemption.Id}' does not exist.");

			coupon.ReleaseRedemption(
				redemption,
				nowUtc);
		}

		await _cancellationRepository.AddAsync(
			OrderCancellation.Record(
				command.OrderId,
				command.CustomerId,
				redemption,
				nowUtc),
			cancellationToken);
	}
}
