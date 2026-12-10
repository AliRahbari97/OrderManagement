using Microsoft.EntityFrameworkCore;
using Ordering.Application.Interfaces;
using Ordering.Domain.Entities.Orders;

namespace Ordering.Infrastructure.Persistence.Repositories;

internal sealed class OrderRepository : IOrderRepository
{
	private readonly OrderingDbContext _dbContext;

	public OrderRepository(OrderingDbContext dbContext)
	{
		_dbContext = dbContext;
	}

	public Task<Order?> GetByIdAsync(
		Guid orderId,
		CancellationToken cancellationToken = default)
	{
		return _dbContext.Orders
			.Include(order => order.Items)
			.SingleOrDefaultAsync(
				order => order.Id == orderId,
				cancellationToken);
	}

	public async Task AddAsync(
		Order order,
		CancellationToken cancellationToken = default)
	{
		await _dbContext.Orders.AddAsync(
			order,
			cancellationToken);
	}
}
