using Discount.Application.Interfaces;
using Discount.Domain.Entities.Coupons;
using Discount.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;

namespace Discount.Infrastructure.Persistence.Repositories;

internal sealed class CouponRepository : ICouponRepository
{
	private readonly DiscountDbContext _dbContext;

	public CouponRepository(DiscountDbContext dbContext)
	{
		_dbContext = dbContext;
	}

	public Task<Coupon?> GetByIdAsync(
		Guid couponId,
		CancellationToken cancellationToken = default)
	{
		return _dbContext.Coupons.SingleOrDefaultAsync(
			coupon => coupon.Id == couponId,
			cancellationToken);
	}

	public async Task<Coupon?> LockByCodeAsync(
		CouponCode code,
		CancellationToken cancellationToken = default)
	{
		// Not composed further: EF would wrap the query, and the lock must stay on this statement.
		var coupons = await _dbContext.Coupons
			.FromSql($"SELECT * FROM discount.coupons WHERE code = {code.Value} FOR UPDATE")
			.ToListAsync(cancellationToken);

		return coupons.SingleOrDefault();
	}

	public async Task<Coupon?> LockByIdAsync(
		Guid couponId,
		CancellationToken cancellationToken = default)
	{
		var coupons = await _dbContext.Coupons
			.FromSql($"SELECT * FROM discount.coupons WHERE id = {couponId} FOR UPDATE")
			.ToListAsync(cancellationToken);

		return coupons.SingleOrDefault();
	}

	public Task<bool> ExistsWithCodeAsync(
		CouponCode code,
		CancellationToken cancellationToken = default)
	{
		return _dbContext.Coupons.AnyAsync(
			coupon => coupon.Code == code,
			cancellationToken);
	}

	public async Task AddAsync(
		Coupon coupon,
		CancellationToken cancellationToken = default)
	{
		await _dbContext.Coupons.AddAsync(
			coupon,
			cancellationToken);
	}
}
