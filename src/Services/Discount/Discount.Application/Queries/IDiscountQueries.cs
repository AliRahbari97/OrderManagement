using BuildingBlocks.Application.Queries;

namespace Discount.Application.Queries;

public interface IDiscountQueries
{
	Task<CouponDto?> GetCouponAsync(
		Guid couponId,
		CancellationToken cancellationToken = default);

	Task<PagedResult<CouponDto>> ListCouponsAsync(
		bool? isActive,
		PageRequest page,
		CancellationToken cancellationToken = default);

	Task<PromotionDto?> GetPromotionAsync(
		Guid promotionId,
		CancellationToken cancellationToken = default);

	Task<PagedResult<PromotionDto>> ListPromotionsAsync(
		bool? isActive,
		PageRequest page,
		CancellationToken cancellationToken = default);

	Task<DiscountEvaluationDto?> GetEvaluationByOrderAsync(
		Guid orderId,
		CancellationToken cancellationToken = default);
}
