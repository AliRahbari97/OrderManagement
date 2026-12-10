using Ordering.Domain.Entities.Orders;

namespace Ordering.Application.Interfaces;

public interface IOrderRepository
{
	Task<Order?> GetByIdAsync(Guid orderId);

	Task AddAsync(Order order);

	Task SaveAsync(Order order);
}