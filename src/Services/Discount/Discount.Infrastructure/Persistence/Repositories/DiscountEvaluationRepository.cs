using Discount.Application.Interfaces;
using Discount.Domain.Entities.Evaluations;
using Microsoft.EntityFrameworkCore;

namespace Discount.Infrastructure.Persistence.Repositories;

internal sealed class DiscountEvaluationRepository : IDiscountEvaluationRepository
{
	private readonly DiscountDbContext _dbContext;

	public DiscountEvaluationRepository(DiscountDbContext dbContext)
	{
		_dbContext = dbContext;
	}

	public Task<bool> ExistsForOrderAsync(
		Guid orderId,
		CancellationToken cancellationToken = default)
	{
		return _dbContext.DiscountEvaluations.AnyAsync(
			evaluation => evaluation.OrderId == orderId,
			cancellationToken);
	}

	public async Task AddAsync(
		DiscountEvaluation evaluation,
		CancellationToken cancellationToken = default)
	{
		await _dbContext.DiscountEvaluations.AddAsync(
			evaluation,
			cancellationToken);
	}
}
