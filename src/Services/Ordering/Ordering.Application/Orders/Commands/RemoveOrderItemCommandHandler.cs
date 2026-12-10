using Ordering.Domain.Entities.Orders;

namespace Ordering.Application.Orders.Commands;

public sealed class RemoveOrderItemCommandHandler
{
	public void Handle(
		RemoveOrderItemCommand command,
		Order order)
	{
		if (order.Id != command.OrderId)
			throw new InvalidOperationException("Order does not match the command.");

		order.RemoveItem(command.ProductId);
	}
}