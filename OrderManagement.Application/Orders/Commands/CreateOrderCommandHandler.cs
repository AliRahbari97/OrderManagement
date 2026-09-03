using OrderManagement.Application.Interfaces;
using OrderManagement.Domain.Entities.Orders;
using OrderManagement.Domain.ValueObjects;

namespace OrderManagement.Application.Orders.Commands;

public sealed class CreateOrderCommandHandler
{
	private readonly IOrderRepository _orderRepository;

	public CreateOrderCommandHandler(
		IOrderRepository orderRepository)
	{
		_orderRepository = orderRepository;
	}

	public async Task<Order> Handle(
		CreateOrderCommand command)
	{
		var address = Address.Create(
			command.Country,
			command.City,
			command.Street,
			command.PostalCode);

		var order = Order.Create(
			command.CustomerId,
			address);

		await _orderRepository.AddAsync(order);

		return order;
	}
}