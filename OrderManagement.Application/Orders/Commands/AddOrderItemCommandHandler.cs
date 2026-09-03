using OrderManagement.Application.Interfaces;

namespace OrderManagement.Application.Orders.Commands;

public sealed class AddOrderItemCommandHandler
{
	private readonly IOrderRepository _orderRepository;

	public AddOrderItemCommandHandler(
		IOrderRepository orderRepository)
	{
		_orderRepository = orderRepository;
	}

	public async Task Handle(
		AddOrderItemCommand command)
	{
		var order = await _orderRepository.GetByIdAsync(command.OrderId);

		if (order is null)
			throw new InvalidOperationException("Order was not found.");

		order.AddItem(
			command.ProductId,
			command.UnitPrice,
			command.Quantity);

		await _orderRepository.SaveAsync(order);
	}
}