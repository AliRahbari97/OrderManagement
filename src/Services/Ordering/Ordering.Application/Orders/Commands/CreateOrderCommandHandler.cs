using BuildingBlocks.Application.Commands;
using Ordering.Application.Interfaces;
using Ordering.Domain.Entities.Orders;
using Ordering.Domain.ValueObjects;

namespace Ordering.Application.Orders.Commands;

public sealed class CreateOrderCommandHandler : ICommandHandler<CreateOrderCommand, Guid>
{
	private readonly IOrderRepository _orderRepository;

	public CreateOrderCommandHandler(
		IOrderRepository orderRepository)
	{
		_orderRepository = orderRepository;
	}

	public async Task<Guid> Handle(
		CreateOrderCommand command,
		CancellationToken cancellationToken = default)
	{
		var address = Address.Create(
			command.Country,
			command.City,
			command.Street,
			command.PostalCode);

		var order = Order.Create(
			command.CustomerId,
			address,
			command.Currency);

		await _orderRepository.AddAsync(
			order,
			cancellationToken);

		return order.Id;
	}
}
