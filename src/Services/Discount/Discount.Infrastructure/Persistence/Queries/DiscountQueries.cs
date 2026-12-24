using System.Linq.Expressions;
using BuildingBlocks.Application.Queries;
using Discount.Application.Queries;
using Discount.Domain.Entities.Coupons;
using Discount.Domain.Entities.Promotions;
using Microsoft.EntityFrameworkCore;

namespace Discount.Infrastructure.Persistence.Queries;

internal sealed class DiscountQueries : IDiscountQueries
{
	private static readonly Expression<Func<Coupon, CouponDto>> ToCouponDto = coupon => new CouponDto(
		coupon.Id,
		coupon.Code.Value,
		coupon.Description,
		new DiscountValueDto(
			coupon.Value.Type.ToString(),
			coupon.Value.Amount,
			coupon.Value.Currency),
		coupon.Validity.StartsOnUtc,
		coupon.Validity.EndsOnUtc,
		coupon.MinimumOrderAmount == null
			? null
			: new MoneyDto(coupon.MinimumOrderAmount.Amount, coupon.MinimumOrderAmount.Currency),
		coupon.MaxRedemptions,
		coupon.MaxRedemptionsPerCustomer,
		coupon.RedemptionCount,
		coupon.IsActive,
		coupon.CreatedOnUtc);

	private static readonly Expression<Func<Promotion, PromotionDto>> ToPromotionDto = promotion => new PromotionDto(
		promotion.Id,
		promotion.Name,
		new DiscountValueDto(
			promotion.Value.Type.ToString(),
			promotion.Value.Amount,
			promotion.Value.Currency),
		promotion.Validity.StartsOnUtc,
		promotion.Validity.EndsOnUtc,
		promotion.MinimumOrderAmount == null
			? null
			: new MoneyDto(promotion.MinimumOrderAmount.Amount, promotion.MinimumOrderAmount.Currency),
		promotion.IsActive,
		promotion.CreatedOnUtc);

	private readonly DiscountDbContext _dbContext;

	public DiscountQueries(DiscountDbContext dbContext)
	{
		_dbContext = dbContext;
	}

	public Task<CouponDto?> GetCouponAsync(
		Guid couponId,
		CancellationToken cancellationToken = default)
	{
		return _dbContext.Coupons
			.AsNoTracking()
			.Where(coupon => coupon.Id == couponId)
			.Select(ToCouponDto)
			.SingleOrDefaultAsync(cancellationToken);
	}

	public async Task<PagedResult<CouponDto>> ListCouponsAsync(
		bool? isActive,
		PageRequest page,
		CancellationToken cancellationToken = default)
	{
		var coupons = _dbContext.Coupons.AsNoTracking();

		if (isActive is not null)
			coupons = coupons.Where(coupon => coupon.IsActive == isActive);

		var totalCount = await coupons.CountAsync(cancellationToken);

		var items = await coupons
			.OrderByDescending(coupon => coupon.Id)
			.Skip(page.Skip)
			.Take(page.PageSize)
			.Select(ToCouponDto)
			.ToListAsync(cancellationToken);

		return new PagedResult<CouponDto>(
			items,
			page.Page,
			page.PageSize,
			totalCount);
	}

	public Task<PromotionDto?> GetPromotionAsync(
		Guid promotionId,
		CancellationToken cancellationToken = default)
	{
		return _dbContext.Promotions
			.AsNoTracking()
			.Where(promotion => promotion.Id == promotionId)
			.Select(ToPromotionDto)
			.SingleOrDefaultAsync(cancellationToken);
	}

	public async Task<PagedResult<PromotionDto>> ListPromotionsAsync(
		bool? isActive,
		PageRequest page,
		CancellationToken cancellationToken = default)
	{
		var promotions = _dbContext.Promotions.AsNoTracking();

		if (isActive is not null)
			promotions = promotions.Where(promotion => promotion.IsActive == isActive);

		var totalCount = await promotions.CountAsync(cancellationToken);

		var items = await promotions
			.OrderByDescending(promotion => promotion.Id)
			.Skip(page.Skip)
			.Take(page.PageSize)
			.Select(ToPromotionDto)
			.ToListAsync(cancellationToken);

		return new PagedResult<PromotionDto>(
			items,
			page.Page,
			page.PageSize,
			totalCount);
	}

	public Task<DiscountEvaluationDto?> GetEvaluationByOrderAsync(
		Guid orderId,
		CancellationToken cancellationToken = default)
	{
		var cancellations = _dbContext.OrderCancellations;

		return _dbContext.DiscountEvaluations
			.AsNoTracking()
			.Where(evaluation => evaluation.OrderId == orderId)
			.Select(evaluation => new DiscountEvaluationDto(
				evaluation.Id,
				evaluation.OrderId,
				evaluation.CustomerId,
				evaluation.Outcome.ToString(),
				evaluation.Subtotal.Currency,
				evaluation.Subtotal.Amount,
				evaluation.Discount.Amount,
				evaluation.Description,
				evaluation.RequestedCouponCode,
				evaluation.AppliedCouponCode,
				evaluation.PromotionId,
				evaluation.RejectionReason,
				evaluation.EvaluatedOnUtc,
				cancellations
					.Where(cancellation => cancellation.OrderId == evaluation.OrderId)
					.Select(cancellation => (DateTime?)cancellation.CancelledOnUtc)
					.FirstOrDefault()))
			.SingleOrDefaultAsync(cancellationToken);
	}
}
