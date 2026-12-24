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
		await LockRowsAsync(
			$"SELECT 1 FROM discount.coupons WHERE code = {code.Value} FOR UPDATE",
			cancellationToken);

		return await GetByCodeAsync(code, cancellationToken);
	}

	public async Task<Coupon?> LockByIdAsync(
		Guid couponId,
		CancellationToken cancellationToken = default)
	{
		await LockRowsAsync(
			$"SELECT 1 FROM discount.coupons WHERE id = {couponId} FOR UPDATE",
			cancellationToken);

		return await GetByIdAsync(couponId, cancellationToken);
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

	/// <summary>
	/// Takes the row lock with its own statement and lets the normal query load the coupon afterwards.
	/// The lock lasts until the transaction ends, and the query runs after it, so it reads the latest
	/// committed row. Loading through FromSql instead would bypass the complex type mapping.
	/// </summary>
	private async Task LockRowsAsync(
		FormattableString sql,
		CancellationToken cancellationToken)
	{
		if (_dbContext.Database.CurrentTransaction is null)
			throw new InvalidOperationException(
				"A coupon can only be locked inside a transaction.");

		await _dbContext.Database.ExecuteSqlAsync(
			sql,
			cancellationToken);
	}

	private Task<Coupon?> GetByCodeAsync(
		CouponCode code,
		CancellationToken cancellationToken)
	{
		return _dbContext.Coupons.SingleOrDefaultAsync(
			coupon => coupon.Code == code,
			cancellationToken);
	}
}
