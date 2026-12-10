using Ordering.Application.Interfaces;

namespace Ordering.Application.Orders.Commands;

public sealed class ConfirmOrderCommandHandler
{
	private readonly IOrderRepository _orderRepository;

	public ConfirmOrderCommandHandler(
		IOrderRepository orderRepository)
	{
		_orderRepository = orderRepository;
	}

	public async Task Handle(
		ConfirmOrderCommand command,
		CancellationToken cancellationToken = default)
	{
		var order = await _orderRepository.GetRequiredAsync(
			command.OrderId,
			cancellationToken);

		order.Confirm();

		await _orderRepository.SaveAsync(
			order,
			cancellationToken);
	}
}
