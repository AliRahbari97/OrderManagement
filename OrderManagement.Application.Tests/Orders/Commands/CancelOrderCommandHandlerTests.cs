using OrderManagement.Application.Orders.Commands;
using OrderManagement.Domain.Entities.Orders;
using OrderManagement.Domain.Enums;
using OrderManagement.Domain.Events;
using OrderManagement.Domain.ValueObjects;

namespace OrderManagement.Application.Tests.Orders.Commands;

public class CancelOrderCommandHandlerTests
{
	[Fact]
	public void Handle_ShouldCancelOrder()
	{
		// Arrange
		var order = Order.Create(
			Guid.NewGuid(),
			CreateAddress());

		var command = new CancelOrderCommand(order.Id);

		var handler = new CancelOrderCommandHandler();

		// Act
		handler.Handle(command, order);

		// Assert
		Assert.Equal(OrderStatus.Cancelled, order.Status);
	}

	[Fact]
	public void Handle_ShouldCreateCancelledDomainEvent()
	{
		// Arrange
		var order = Order.Create(
			Guid.NewGuid(),
			CreateAddress());

		var command = new CancelOrderCommand(order.Id);

		var handler = new CancelOrderCommandHandler();

		// Act
		handler.Handle(command, order);

		// Assert
		var domainEvent = Assert.Single(order.DomainEvents);

		var cancelledEvent =
			Assert.IsType<OrderCancelledDomainEvent>(domainEvent);

		Assert.Equal(order.Id, cancelledEvent.OrderId);
	}

	[Fact]
	public void Handle_ShouldThrow_WhenOrderIdDoesNotMatch()
	{
		// Arrange
		var order = Order.Create(
			Guid.NewGuid(),
			CreateAddress());

		var command = new CancelOrderCommand(Guid.NewGuid());

		var handler = new CancelOrderCommandHandler();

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