using Ordering.Application.Interfaces;
using Ordering.Domain.Entities.Orders;

namespace Ordering.Application.Tests.Fakes;

public class FakeOrderRepository : IOrderRepository
{
	public List<Order> Orders { get; } = new();

	public int SaveCount { get; private set; }

	public Task<Order?> GetByIdAsync(
		Guid orderId,
		CancellationToken cancellationToken = default)
	{
		var order = Orders.FirstOrDefault(x => x.Id == orderId);

		return Task.FromResult(order);
	}

	public Task AddAsync(
		Order order,
		CancellationToken cancellationToken = default)
	{
		Orders.Add(order);

		return Task.CompletedTask;
	}

	public Task SaveAsync(
		Order order,
		CancellationToken cancellationToken = default)
	{
		SaveCount++;

		return Task.CompletedTask;
	}
}
