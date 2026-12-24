using Discount.Application.Interfaces;
using Discount.Domain.Entities.Cancellations;
using Microsoft.EntityFrameworkCore;

namespace Discount.Infrastructure.Persistence.Repositories;

internal sealed class OrderCancellationRepository : IOrderCancellationRepository
{
	private readonly DiscountDbContext _dbContext;

	public OrderCancellationRepository(DiscountDbContext dbContext)
	{
		_dbContext = dbContext;
	}

	public Task<bool> ExistsForOrderAsync(
		Guid orderId,
		CancellationToken cancellationToken = default)
	{
		return _dbContext.OrderCancellations.AnyAsync(
			cancellation => cancellation.OrderId == orderId,
			cancellationToken);
	}

	public async Task AddAsync(
		OrderCancellation cancellation,
		CancellationToken cancellationToken = default)
	{
		await _dbContext.OrderCancellations.AddAsync(
			cancellation,
			cancellationToken);
	}
}
