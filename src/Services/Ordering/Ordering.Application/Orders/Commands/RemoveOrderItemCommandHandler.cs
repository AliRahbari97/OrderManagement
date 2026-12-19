using BuildingBlocks.Application.Commands;
using Ordering.Application.Interfaces;

namespace Ordering.Application.Orders.Commands;

public sealed class RemoveOrderItemCommandHandler : ICommandHandler<RemoveOrderItemCommand>
{
	private readonly IOrderRepository _orderRepository;

	public RemoveOrderItemCommandHandler(
		IOrderRepository orderRepository)
	{
		_orderRepository = orderRepository;
	}

	public async Task Handle(
		RemoveOrderItemCommand command,
		CancellationToken cancellationToken = default)
	{
		var order = await _orderRepository.GetRequiredAsync(
			command.OrderId,
			cancellationToken);

		order.RemoveItem(command.ProductId);
	}
}
