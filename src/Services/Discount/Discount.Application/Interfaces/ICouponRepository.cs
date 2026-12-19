using Discount.Domain.Entities.Coupons;
using Discount.Domain.ValueObjects;

namespace Discount.Application.Interfaces;

public interface ICouponRepository
{
	Task<Coupon?> GetByIdAsync(
		Guid couponId,
		CancellationToken cancellationToken = default);

	Task<Coupon?> GetByCodeAsync(
		CouponCode code,
		CancellationToken cancellationToken = default);

	Task<bool> ExistsWithCodeAsync(
		CouponCode code,
		CancellationToken cancellationToken = default);

	Task AddAsync(
		Coupon coupon,
		CancellationToken cancellationToken = default);
}
