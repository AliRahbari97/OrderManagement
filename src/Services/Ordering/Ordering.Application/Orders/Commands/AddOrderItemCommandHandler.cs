using BuildingBlocks.Application.Commands;
using BuildingBlocks.Domain;
using Ordering.Application.Interfaces;

namespace Ordering.Application.Orders.Commands;

public sealed class AddOrderItemCommandHandler : ICommandHandler<AddOrderItemCommand>
{
	private readonly IOrderRepository _orderRepository;

	public AddOrderItemCommandHandler(
		IOrderRepository orderRepository)
	{
		_orderRepository = orderRepository;
	}

	public async Task Handle(
		AddOrderItemCommand command,
		CancellationToken cancellationToken = default)
	{
		var order = await _orderRepository.GetRequiredAsync(
			command.OrderId,
			cancellationToken);

		order.AddItem(
			command.ProductId,
			Money.Create(
				command.UnitPrice,
				command.Currency),
			command.Quantity);
	}
}
