using Discount.Domain.Entities.Coupons;
using Discount.Domain.ValueObjects;

namespace Discount.Application.Interfaces;

public interface ICouponRepository
{
	Task<Coupon?> GetByIdAsync(
		Guid couponId,
		CancellationToken cancellationToken = default);

	/// <summary>
	/// Loads the coupon and locks its row until the transaction ends, so a concurrent redemption or release
	/// of the same coupon waits instead of failing on the row version.
	/// </summary>
	Task<Coupon?> LockByCodeAsync(
		CouponCode code,
		CancellationToken cancellationToken = default);

	/// <inheritdoc cref="LockByCodeAsync"/>
	Task<Coupon?> LockByIdAsync(
		Guid couponId,
		CancellationToken cancellationToken = default);

	Task<bool> ExistsWithCodeAsync(
		CouponCode code,
		CancellationToken cancellationToken = default);

	Task AddAsync(
		Coupon coupon,
		CancellationToken cancellationToken = default);
}
