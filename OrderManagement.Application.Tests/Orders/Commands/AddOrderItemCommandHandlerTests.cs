using OrderManagement.Application.Orders.Commands;
using OrderManagement.Domain.Entities.Orders;
using OrderManagement.Domain.ValueObjects;

namespace OrderManagement.Application.Tests.Orders.Commands;

public class AddOrderItemCommandHandlerTests
{
	[Fact]
	public void Handle_ShouldAddItemToOrder()
	{
		// Arrange
		var order = Order.Create(
			Guid.NewGuid(),
			CreateAddress());

		var productId = Guid.NewGuid();

		var command = new AddOrderItemCommand(
			order.Id,
			productId,
			100m,
			2);

		var handler = new AddOrderItemCommandHandler();

		// Act
		handler.Handle(command, order);

		// Assert
		var item = Assert.Single(order.Items);

		Assert.Equal(productId, item.ProductId);
		Assert.Equal(100m, item.UnitPrice);
		Assert.Equal(2, item.Quantity);
		Assert.Equal(200m, item.Total);
		Assert.Equal(200m, order.TotalAmount);
	}

	[Fact]
	public void Handle_ShouldThrow_WhenOrderIdDoesNotMatch()
	{
		// Arrange
		var order = Order.Create(
			Guid.NewGuid(),
			CreateAddress());

		var command = new AddOrderItemCommand(
			Guid.NewGuid(),
			Guid.NewGuid(),
			100m,
			2);

		var handler = new AddOrderItemCommandHandler();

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