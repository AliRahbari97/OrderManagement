using BuildingBlocks.Application.Commands;
using Ordering.Application.Interfaces;

namespace Ordering.Application.Orders.Commands;

public sealed class CancelOrderCommandHandler : ICommandHandler<CancelOrderCommand>
{
	private readonly IOrderRepository _orderRepository;

	public CancelOrderCommandHandler(
		IOrderRepository orderRepository)
	{
		_orderRepository = orderRepository;
	}

	public async Task Handle(
		CancelOrderCommand command,
		CancellationToken cancellationToken = default)
	{
		var order = await _orderRepository.GetRequiredAsync(
			command.OrderId,
			cancellationToken);

		order.Cancel();
	}
}
