using Discount.Domain.Entities.Cancellations;

namespace Discount.Application.Interfaces;

public interface IOrderCancellationRepository
{
	Task<bool> ExistsForOrderAsync(
		Guid orderId,
		CancellationToken cancellationToken = default);

	Task AddAsync(
		OrderCancellation cancellation,
		CancellationToken cancellationToken = default);
}
