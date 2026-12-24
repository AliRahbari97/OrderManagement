using BuildingBlocks.Domain;
using Discount.Domain.Enums;

namespace Discount.Domain.Entities.Coupons;

/// <summary>
/// One use of a coupon by one order. A separate aggregate so that a popular coupon does not have to load
/// every redemption it ever had.
/// </summary>
public class CouponRedemption : AggregateRoot<Guid>
{
	private CouponRedemption()
	{
		DiscountAmount = null!;
	}

	public Guid CouponId { get; private set; }

	public Guid OrderId { get; private set; }

	public Guid CustomerId { get; private set; }

	public Money DiscountAmount { get; private set; }

	public RedemptionStatus Status { get; private set; }

	public DateTime RedeemedOnUtc { get; private set; }

	public DateTime? ReleasedOnUtc { get; private set; }

	internal static CouponRedemption Create(
		Guid couponId,
		Guid orderId,
		Guid customerId,
		Money discountAmount,
		DateTime redeemedOnUtc)
	{
		if (orderId == Guid.Empty)
			throw new ArgumentException(
				"OrderId is required.",
				nameof(orderId));

		if (customerId == Guid.Empty)
			throw new ArgumentException(
				"CustomerId is required.",
				nameof(customerId));

		return new CouponRedemption
		{
			Id = Guid.CreateVersion7(),
			CouponId = couponId,
			OrderId = orderId,
			CustomerId = customerId,
			DiscountAmount = discountAmount,
			Status = RedemptionStatus.Redeemed,
			RedeemedOnUtc = redeemedOnUtc
		};
	}

	internal void Release(DateTime releasedOnUtc)
	{
		Status = RedemptionStatus.Released;
		ReleasedOnUtc = releasedOnUtc;
	}
}
