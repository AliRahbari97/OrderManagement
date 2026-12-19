using BuildingBlocks.Application.Queries;
using Microsoft.EntityFrameworkCore;
using Ordering.Application.Orders.Queries;

namespace Ordering.Infrastructure.Persistence.Queries;

internal sealed class OrderQueries : IOrderQueries
{
	private readonly OrderingDbContext _dbContext;

	public OrderQueries(OrderingDbContext dbContext)
	{
		_dbContext = dbContext;
	}

	public Task<OrderDetailsDto?> GetByIdAsync(
		Guid orderId,
		CancellationToken cancellationToken = default)
	{
		return _dbContext.Orders
			.AsNoTracking()
			.Where(order => order.Id == orderId)
			.Select(order => new OrderDetailsDto(
				order.Id,
				order.CustomerId,
				order.Status.ToString(),
				order.Currency,
				new AddressDto(
					order.ShippingAddress.Country,
					order.ShippingAddress.City,
					order.ShippingAddress.Street,
					order.ShippingAddress.PostalCode),
				order.CouponCode,
				order.AppliedDiscount == null
					? null
					: order.AppliedDiscount.Description,
				order.RejectionReason,
				Math.Round(order.Items.Sum(item => item.UnitPrice.Amount * item.Quantity), 2),
				order.AppliedDiscount == null
					? 0m
					: order.AppliedDiscount.Amount.Amount,
				order.Items
					.OrderBy(item => item.Id)
					.Select(item => new OrderItemDto(
						item.ProductId,
						item.UnitPrice.Amount,
						item.Quantity))
					.ToList()))
			.SingleOrDefaultAsync(cancellationToken);
	}

	public async Task<PagedResult<OrderSummaryDto>> ListAsync(
		OrderListFilter filter,
		CancellationToken cancellationToken = default)
	{
		var orders = _dbContext.Orders.AsNoTracking();

		if (filter.Status is not null)
			orders = orders.Where(order => order.Status == filter.Status);

		if (filter.CustomerId is not null)
			orders = orders.Where(order => order.CustomerId == filter.CustomerId);

		var totalCount = await orders.CountAsync(cancellationToken);

		var items = await orders
			.OrderByDescending(order => order.Id)
			.Skip((filter.Page - 1) * filter.PageSize)
			.Take(filter.PageSize)
			.Select(order => new OrderSummaryDto(
				order.Id,
				order.CustomerId,
				order.Status.ToString(),
				order.Currency,
				order.Items.Count,
				Math.Round(order.Items.Sum(item => item.UnitPrice.Amount * item.Quantity), 2),
				order.AppliedDiscount == null
					? 0m
					: order.AppliedDiscount.Amount.Amount))
			.ToListAsync(cancellationToken);

		return new PagedResult<OrderSummaryDto>(
			items,
			filter.Page,
			filter.PageSize,
			totalCount);
	}
}
