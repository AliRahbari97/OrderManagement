using BuildingBlocks.Application.Commands;
using BuildingBlocks.Domain;
using Ordering.Application.Interfaces;
using Ordering.Domain.ValueObjects;

namespace Ordering.Application.Orders.Commands;

public sealed class ApplyOrderDiscountCommandHandler : ICommandHandler<ApplyOrderDiscountCommand>
{
	private readonly IOrderRepository _orderRepository;

	public ApplyOrderDiscountCommandHandler(
		IOrderRepository orderRepository)
	{
		_orderRepository = orderRepository;
	}

	public async Task Handle(
		ApplyOrderDiscountCommand command,
		CancellationToken cancellationToken = default)
	{
		var order = await _orderRepository.GetRequiredAsync(
			command.OrderId,
			cancellationToken);

		var discount = AppliedDiscount.Create(
			Money.Create(
				command.Amount,
				command.Currency),
			command.CouponCode,
			command.Description);

		order.ApplyDiscount(discount);
	}
}
