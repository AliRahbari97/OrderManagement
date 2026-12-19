using BuildingBlocks.Application.Queries;

namespace Ordering.Application.Orders.Queries;

public interface IOrderQueries
{
	Task<OrderDetailsDto?> GetByIdAsync(
		Guid orderId,
		CancellationToken cancellationToken = default);

	Task<PagedResult<OrderSummaryDto>> ListAsync(
		OrderListFilter filter,
		CancellationToken cancellationToken = default);
}
