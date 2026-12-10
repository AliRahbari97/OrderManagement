using Ordering.Domain.Entities.Orders;

namespace Ordering.Application.Interfaces;

public interface IOrderRepository
{
	Task<Order?> GetByIdAsync(
		Guid orderId,
		CancellationToken cancellationToken = default);

	Task AddAsync(
		Order order,
		CancellationToken cancellationToken = default);

	Task SaveAsync(
		Order order,
		CancellationToken cancellationToken = default);
}
