using BuildingBlocks.Domain;
using Discount.Domain.Entities.Coupons;

namespace Discount.Domain.Entities.Cancellations;

/// <summary>
/// Records that an order was cancelled. <c>OrderCancelled</c> and <c>OrderPlaced</c> travel on different
/// queues, so the cancellation can arrive first. Remembering it makes a late <c>OrderPlaced</c> harmless:
/// the order is not evaluated and no coupon is redeemed for it.
/// </summary>
public class OrderCancellation : AggregateRoot<Guid>
{
	private OrderCancellation()
	{
	}

	public Guid OrderId { get; private set; }

	public Guid CustomerId { get; private set; }

	/// <summary>The redemption given back because of this cancellation, if the order had one.</summary>
	public Guid? ReleasedRedemptionId { get; private set; }

	public DateTime CancelledOnUtc { get; private set; }

	public static OrderCancellation Record(
		Guid orderId,
		Guid customerId,
		CouponRedemption? releasedRedemption,
		DateTime cancelledOnUtc)
	{
		if (orderId == Guid.Empty)
			throw new ArgumentException(
				"OrderId is required.",
				nameof(orderId));

		if (releasedRedemption is not null && releasedRedemption.OrderId != orderId)
			throw new ArgumentException(
				"The redemption belongs to another order.",
				nameof(releasedRedemption));

		return new OrderCancellation
		{
			Id = Guid.CreateVersion7(),
			OrderId = orderId,
			CustomerId = customerId,
			ReleasedRedemptionId = releasedRedemption?.Id,
			CancelledOnUtc = cancelledOnUtc
		};
	}
}
