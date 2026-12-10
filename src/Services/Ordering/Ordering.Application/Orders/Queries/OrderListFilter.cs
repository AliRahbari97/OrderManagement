using Ordering.Domain.Enums;

namespace Ordering.Application.Orders.Queries;

public sealed record OrderListFilter
{
	public const int MaxPageSize = 100;

	public OrderListFilter(
		OrderStatus? status,
		Guid? customerId,
		int page,
		int pageSize)
	{
		if (page < 1)
			throw new ArgumentOutOfRangeException(
				nameof(page),
				"Page must be 1 or greater.");

		if (pageSize is < 1 or > MaxPageSize)
			throw new ArgumentOutOfRangeException(
				nameof(pageSize),
				$"Page size must be between 1 and {MaxPageSize}.");

		Status = status;
		CustomerId = customerId;
		Page = page;
		PageSize = pageSize;
	}

	public OrderStatus? Status { get; }

	public Guid? CustomerId { get; }

	public int Page { get; }

	public int PageSize { get; }
}
