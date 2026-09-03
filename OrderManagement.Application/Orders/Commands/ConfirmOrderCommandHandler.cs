using OrderManagement.Domain.Entities.Orders;

namespace OrderManagement.Application.Orders.Commands;

public sealed class ConfirmOrderCommandHandler
{
	public void Handle(
		ConfirmOrderCommand command,
		Order order)
	{
		if (order.Id != command.OrderId)
			throw new InvalidOperationException("Order does not match the command.");

		order.Confirm();
	}
}