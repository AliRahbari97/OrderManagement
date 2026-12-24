using Discount.Domain.Entities.Coupons;

namespace Discount.Application.Interfaces;

public interface ICouponRedemptionRepository
{
	/// <summary>Counts the redemptions of a coupon by one customer that have not been released.</summary>
	Task<int> CountRedeemedAsync(
		Guid couponId,
		Guid customerId,
		CancellationToken cancellationToken = default);

	Task<CouponRedemption?> GetByOrderAsync(
		Guid orderId,
		CancellationToken cancellationToken = default);

	Task AddAsync(
		CouponRedemption redemption,
		CancellationToken cancellationToken = default);
}
