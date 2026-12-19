using Discount.Application.Interfaces;
using Discount.Domain.Entities.Promotions;
using Microsoft.EntityFrameworkCore;

namespace Discount.Infrastructure.Persistence.Repositories;

internal sealed class PromotionRepository : IPromotionRepository
{
	private readonly DiscountDbContext _dbContext;

	public PromotionRepository(DiscountDbContext dbContext)
	{
		_dbContext = dbContext;
	}

	public Task<Promotion?> GetByIdAsync(
		Guid promotionId,
		CancellationToken cancellationToken = default)
	{
		return _dbContext.Promotions.SingleOrDefaultAsync(
			promotion => promotion.Id == promotionId,
			cancellationToken);
	}

	public async Task<IReadOnlyList<Promotion>> ListActiveAsync(
		DateTime nowUtc,
		CancellationToken cancellationToken = default)
	{
		return await _dbContext.Promotions
			.AsNoTracking()
			.Where(promotion => promotion.IsActive
				&& promotion.Validity.StartsOnUtc <= nowUtc
				&& (promotion.Validity.EndsOnUtc == null || promotion.Validity.EndsOnUtc > nowUtc))
			.OrderBy(promotion => promotion.Id)
			.ToListAsync(cancellationToken);
	}

	public async Task AddAsync(
		Promotion promotion,
		CancellationToken cancellationToken = default)
	{
		await _dbContext.Promotions.AddAsync(
			promotion,
			cancellationToken);
	}
}
