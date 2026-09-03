using OrderManagement.Domain.Entities.Orders;

namespace OrderManagement.Application.Interfaces;

public interface IOrderRepository
{
	Task<Order?> GetByIdAsync(Guid orderId);

	Task AddAsync(Order order);

	Task SaveAsync(Order order);
}