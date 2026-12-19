using Ordering.Application.Exceptions;
using Ordering.Domain.Entities.Orders;

namespace Ordering.Application.Interfaces;

public static class OrderRepositoryExtensions
{
	public static async Task<Order> GetRequiredAsync(
		this IOrderRepository repository,
		Guid orderId,
		CancellationToken cancellationToken = default)
	{
		return await repository.GetByIdAsync(orderId, cancellationToken)
			?? throw new OrderNotFoundException(orderId);
	}
}
