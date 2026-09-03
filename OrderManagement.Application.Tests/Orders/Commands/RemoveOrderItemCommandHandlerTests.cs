using OrderManagement.Application.Orders.Commands;
using OrderManagement.Domain.Entities.Orders;
using OrderManagement.Domain.ValueObjects;

namespace OrderManagement.Application.Tests.Orders.Commands;

public class RemoveOrderItemCommandHandlerTests
{
	[Fact]
	public void Handle_ShouldRemoveItemFromOrder()
	{
		// Arrange
		var order = Order.Create(
			Guid.NewGuid(),
			CreateAddress());

		var productId = Guid.NewGuid();

		order.AddItem(
			productId,
			100m,
			2);

		var command = new RemoveOrderItemCommand(
			order.Id,
			productId);

		var handler = new RemoveOrderItemCommandHandler();

		// Act
		handler.Handle(command, order);

		// Assert
		Assert.Empty(order.Items);
		Assert.Equal(0m, order.TotalAmount);
	}

	[Fact]
	public void Handle_ShouldThrow_WhenOrderIdDoesNotMatch()
	{
		// Arrange
		var order = Order.Create(
			Guid.NewGuid(),
			CreateAddress());

		var command = new RemoveOrderItemCommand(
			Guid.NewGuid(),
			Guid.NewGuid());

		var handler = new RemoveOrderItemCommandHandler();

		// Act & Assert
		Assert.Throws<InvalidOperationException>(
			() => handler.Handle(command, order));
	}

	private static Address CreateAddress()
	{
		return Address.Create(
			"Germany",
			"Berlin",
			"Main Street 1",
			"10115");
	}
}