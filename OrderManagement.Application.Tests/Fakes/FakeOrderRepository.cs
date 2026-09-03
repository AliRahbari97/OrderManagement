using OrderManagement.Application.Interfaces;
using OrderManagement.Domain.Entities.Orders;

namespace OrderManagement.Application.Tests.Fakes;

public class FakeOrderRepository : IOrderRepository
{
	public List<Order> Orders { get; } = new();

	public Task<Order?> GetByIdAsync(Guid orderId)
	{
		var order = Orders.FirstOrDefault(x => x.Id == orderId);

		return Task.FromResult(order);
	}

	public Task AddAsync(Order order)
	{
		Orders.Add(order);

		return Task.CompletedTask;
	}

	public Task SaveAsync(Order order)
	{
		return Task.CompletedTask;
	}
}