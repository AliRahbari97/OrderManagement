using Discount.Application.Interfaces;
using Discount.Domain.Entities.Coupons;
using Discount.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Discount.Infrastructure.Persistence.Repositories;

internal sealed class CouponRedemptionRepository : ICouponRedemptionRepository
{
	private readonly DiscountDbContext _dbContext;

	public CouponRedemptionRepository(DiscountDbContext dbContext)
	{
		_dbContext = dbContext;
	}

	public Task<int> CountRedeemedAsync(
		Guid couponId,
		Guid customerId,
		CancellationToken cancellationToken = default)
	{
		return _dbContext.CouponRedemptions.CountAsync(
			redemption => redemption.CouponId == couponId
				&& redemption.CustomerId == customerId
				&& redemption.Status == RedemptionStatus.Redeemed,
			cancellationToken);
	}

	public Task<CouponRedemption?> GetByOrderAsync(
		Guid orderId,
		CancellationToken cancellationToken = default)
	{
		return _dbContext.CouponRedemptions.SingleOrDefaultAsync(
			redemption => redemption.OrderId == orderId,
			cancellationToken);
	}

	public async Task AddAsync(
		CouponRedemption redemption,
		CancellationToken cancellationToken = default)
	{
		await _dbContext.CouponRedemptions.AddAsync(
			redemption,
			cancellationToken);
	}
}
