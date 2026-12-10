using Ordering.Application.Interfaces;

namespace Ordering.Application.Orders.Commands;

public sealed class PlaceOrderCommandHandler
{
	private readonly IOrderRepository _orderRepository;

	public PlaceOrderCommandHandler(
		IOrderRepository orderRepository)
	{
		_orderRepository = orderRepository;
	}

	public async Task Handle(
		PlaceOrderCommand command,
		CancellationToken cancellationToken = default)
	{
		var order = await _orderRepository.GetRequiredAsync(
			command.OrderId,
			cancellationToken);

		order.Place(command.CouponCode);

		await _orderRepository.SaveAsync(
			order,
			cancellationToken);
	}
}
