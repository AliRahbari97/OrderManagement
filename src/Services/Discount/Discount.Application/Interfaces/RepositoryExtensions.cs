using Discount.Application.Exceptions;
using Discount.Domain.Entities.Coupons;
using Discount.Domain.Entities.Promotions;

namespace Discount.Application.Interfaces;

public static class RepositoryExtensions
{
	public static async Task<Coupon> GetRequiredAsync(
		this ICouponRepository repository,
		Guid couponId,
		CancellationToken cancellationToken = default)
	{
		return await repository.GetByIdAsync(couponId, cancellationToken)
			?? throw new CouponNotFoundException(couponId);
	}

	public static async Task<Promotion> GetRequiredAsync(
		this IPromotionRepository repository,
		Guid promotionId,
		CancellationToken cancellationToken = default)
	{
		return await repository.GetByIdAsync(promotionId, cancellationToken)
			?? throw new PromotionNotFoundException(promotionId);
	}
}
