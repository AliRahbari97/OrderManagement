using OrderManagement.Application.Orders.Commands;
using OrderManagement.Domain.Entities.Orders;
using OrderManagement.Domain.Enums;
using OrderManagement.Domain.Events;
using OrderManagement.Domain.ValueObjects;

namespace OrderManagement.Application.Tests.Orders.Commands;

public class ConfirmOrderCommandHandlerTests
{
	[Fact]
	public void Handle_ShouldConfirmOrder()
	{
		// Arrange
		var order = Order.Create(
			Guid.NewGuid(),
			CreateAddress());

		order.AddItem(
			Guid.NewGuid(),
			100m,
			2);

		var command = new ConfirmOrderCommand(order.Id);

		var handler = new ConfirmOrderCommandHandler();

		// Act
		handler.Handle(command, order);

		// Assert
		Assert.Equal(OrderStatus.Confirmed, order.Status);
	}

	[Fact]
	public void Handle_ShouldCreateConfirmedDomainEvent()
	{
		// Arrange
		var order = Order.Create(
			Guid.NewGuid(),
			CreateAddress());

		order.AddItem(
			Guid.NewGuid(),
			100m,
			2);

		var command = new ConfirmOrderCommand(order.Id);

		var handler = new ConfirmOrderCommandHandler();

		// Act
		handler.Handle(command, order);

		// Assert
		var domainEvent = Assert.Single(order.DomainEvents);

		var confirmedEvent =
			Assert.IsType<OrderConfirmedDomainEvent>(domainEvent);

		Assert.Equal(order.Id, confirmedEvent.OrderId);
	}

	[Fact]
	public void Handle_ShouldThrow_WhenOrderIdDoesNotMatch()
	{
		// Arrange
		var order = Order.Create(
			Guid.NewGuid(),
			CreateAddress());

		var command = new ConfirmOrderCommand(Guid.NewGuid());

		var handler = new ConfirmOrderCommandHandler();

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