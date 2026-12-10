using BuildingBlocks.Domain;
using Ordering.Domain.Entities.Orders;
using Ordering.Domain.Enums;
using Ordering.Domain.Events;
using Ordering.Domain.ValueObjects;

namespace Ordering.Domain.Tests.Orders;

public class OrderTests
{
	private static Money Euros(decimal amount)
	{
		return Money.Create(amount, "EUR");
	}

	private static Address CreateAddress()
	{
		return Address.Create(
			"Germany",
			"Berlin",
			"Main Street 1",
			"10115");
	}

	[Fact]
	public void Create_ShouldCreatePendingOrder()
	{
		// Arrange
		var customerId = Guid.NewGuid();

		// Act
		var order = Order.Create(
			customerId,
			CreateAddress(),
			"EUR");

		// Assert
		Assert.NotEqual(Guid.Empty, order.Id);
		Assert.Equal(customerId, order.CustomerId);
		Assert.Equal(OrderStatus.Pending, order.Status);
		Assert.Empty(order.Items);
		Assert.Equal(Euros(0m), order.Subtotal);
		Assert.Empty(order.DomainEvents);
	}
	[Fact]
	public void Create_WithEmptyCustomerId_ShouldThrow()
	{
		// Act & Assert
		Assert.Throws<ArgumentException>(
			() => Order.Create(
				Guid.Empty,
				CreateAddress(),
				"EUR"));
	}

	[Fact]
	public void AddItem_ShouldAddItemToOrder()
	{
		// Arrange
		var order = Order.Create(
			Guid.NewGuid(),
			CreateAddress(),
			"EUR");

		var productId = Guid.NewGuid();

		// Act
		order.AddItem(
			productId,
			Euros(100m),
			2);

		// Assert
		var item = Assert.Single(order.Items);

		Assert.Equal(productId, item.ProductId);
		Assert.Equal(Euros(100m), item.UnitPrice);
		Assert.Equal(2, item.Quantity);
		Assert.Equal(Euros(200m), item.Total);
		Assert.Equal(Euros(200m), order.Subtotal);
	}

	[Fact]
	public void AddItem_WithInvalidProductId_ShouldThrow()
	{
		// Arrange
		var order = Order.Create(
			Guid.NewGuid(),
			CreateAddress(),
			"EUR");

		// Act & Assert
		Assert.Throws<ArgumentException>(
			() => order.AddItem(
				Guid.Empty,
				Euros(100m),
				1));
	}

	[Fact]
	public void AddItem_WithNegativePrice_ShouldThrow()
	{
		// Arrange
		var order = Order.Create(
			Guid.NewGuid(),
			CreateAddress(),
			"EUR");

		// Act & Assert
		Assert.Throws<ArgumentException>(
			() => order.AddItem(
				Guid.NewGuid(),
				Euros(-10m),
				1));
	}

	[Fact]
	public void AddItem_WithZeroQuantity_ShouldThrow()
	{
		// Arrange
		var order = Order.Create(
			Guid.NewGuid(),
			CreateAddress(),
			"EUR");

		// Act & Assert
		Assert.Throws<ArgumentException>(
			() => order.AddItem(
				Guid.NewGuid(),
				Euros(100m),
				0));
	}

	[Fact]
	public void AddItem_WithNegativeQuantity_ShouldThrow()
	{
		// Arrange
		var order = Order.Create(
			Guid.NewGuid(),
			CreateAddress(),
			"EUR");

		// Act & Assert
		Assert.Throws<ArgumentException>(
			() => order.AddItem(
				Guid.NewGuid(),
				Euros(100m),
				-1));
	}

	[Fact]
	public void RemoveItem_ShouldRemoveItemFromOrder()
	{
		// Arrange
		var order = Order.Create(
			Guid.NewGuid(),
			CreateAddress(),
			"EUR");

		var productId = Guid.NewGuid();

		order.AddItem(
			productId,
			Euros(100m),
			2);

		// Act
		order.RemoveItem(productId);

		// Assert
		Assert.Empty(order.Items);
		Assert.Equal(Euros(0m), order.Subtotal);
	}

	[Fact]
	public void RemoveItem_WithNonExistingProduct_ShouldThrow()
	{
		// Arrange
		var order = Order.Create(
			Guid.NewGuid(),
			CreateAddress(),
			"EUR");

		// Act & Assert
		Assert.Throws<DomainException>(
			() => order.RemoveItem(Guid.NewGuid()));
	}

	[Fact]
	public void Confirm_WithoutItems_ShouldThrow()
	{
		// Arrange
		var order = Order.Create(
			Guid.NewGuid(),
			CreateAddress(),
			"EUR");

		// Act & Assert
		Assert.Throws<DomainException>(
			() => order.Confirm());

		Assert.Empty(order.DomainEvents);
	}

	[Fact]
	public void Confirm_WithItems_ShouldChangeStatusToConfirmed()
	{
		// Arrange
		var order = Order.Create(
			Guid.NewGuid(),
			CreateAddress(),
			"EUR");

		order.AddItem(
			Guid.NewGuid(),
			Euros(100m),
			1);

		// Act
		order.Confirm();

		// Assert
		Assert.Equal(
			OrderStatus.Confirmed,
			order.Status);
	}

	[Fact]
	public void Confirm_WithItems_ShouldRaiseOrderConfirmedDomainEvent()
	{
		// Arrange
		var order = Order.Create(
			Guid.NewGuid(),
			CreateAddress(),
			"EUR");

		order.AddItem(
			Guid.NewGuid(),
			Euros(100m),
			1);

		// Act
		order.Confirm();

		// Assert
		var domainEvent = Assert.Single(
			order.DomainEvents);

		var confirmedEvent =
			Assert.IsType<OrderConfirmedDomainEvent>(
				domainEvent);

		Assert.Equal(
			order.Id,
			confirmedEvent.OrderId);
	}

	[Fact]
	public void Confirm_AlreadyConfirmedOrder_ShouldThrow()
	{
		// Arrange
		var order = Order.Create(
			Guid.NewGuid(),
			CreateAddress(),
			"EUR");

		order.AddItem(
			Guid.NewGuid(),
			Euros(100m),
			1);

		order.Confirm();

		// Act & Assert
		Assert.Throws<DomainException>(
			() => order.Confirm());

		Assert.Single(order.DomainEvents);
	}

	[Fact]
	public void AddItem_ToConfirmedOrder_ShouldThrow()
	{
		// Arrange
		var order = Order.Create(
			Guid.NewGuid(),
			CreateAddress(),
			"EUR");

		order.AddItem(
			Guid.NewGuid(),
			Euros(100m),
			1);

		order.Confirm();

		// Act & Assert
		Assert.Throws<DomainException>(
			() => order.AddItem(
				Guid.NewGuid(),
				Euros(200m),
				1));
	}

	[Fact]
	public void RemoveItem_FromConfirmedOrder_ShouldThrow()
	{
		// Arrange
		var order = Order.Create(
			Guid.NewGuid(),
			CreateAddress(),
			"EUR");

		var productId = Guid.NewGuid();

		order.AddItem(
			productId,
			Euros(100m),
			1);

		order.Confirm();

		// Act & Assert
		Assert.Throws<DomainException>(
			() => order.RemoveItem(productId));
	}

	[Fact]
	public void Cancel_PendingOrder_ShouldChangeStatusToCancelled()
	{
		// Arrange
		var order = Order.Create(
			Guid.NewGuid(),
			CreateAddress(),
			"EUR");

		// Act
		order.Cancel();

		// Assert
		Assert.Equal(
			OrderStatus.Cancelled,
			order.Status);
	}

	[Fact]
	public void Cancel_PendingOrder_ShouldRaiseOrderCancelledDomainEvent()
	{
		// Arrange
		var order = Order.Create(
			Guid.NewGuid(),
			CreateAddress(),
			"EUR");

		// Act
		order.Cancel();

		// Assert
		var domainEvent = Assert.Single(
			order.DomainEvents);

		var cancelledEvent =
			Assert.IsType<OrderCancelledDomainEvent>(
				domainEvent);

		Assert.Equal(
			order.Id,
			cancelledEvent.OrderId);
	}

	[Fact]
	public void Cancel_ConfirmedOrder_ShouldChangeStatusToCancelled()
	{
		// Arrange
		var order = Order.Create(
			Guid.NewGuid(),
			CreateAddress(),
			"EUR");

		order.AddItem(
			Guid.NewGuid(),
			Euros(100m),
			1);

		order.Confirm();

		// Act
		order.Cancel();

		// Assert
		Assert.Equal(
			OrderStatus.Cancelled,
			order.Status);
	}

	[Fact]
	public void Cancel_ConfirmedOrder_ShouldRaiseOrderCancelledDomainEvent()
	{
		// Arrange
		var order = Order.Create(
			Guid.NewGuid(),
			CreateAddress(),
			"EUR");

		order.AddItem(
			Guid.NewGuid(),
			Euros(100m),
			1);

		order.Confirm();

		// Act
		order.Cancel();

		// Assert
		var domainEvent = Assert.Single(
			order.DomainEvents,
			x => x is OrderCancelledDomainEvent);

		var cancelledEvent =
			Assert.IsType<OrderCancelledDomainEvent>(
				domainEvent);

		Assert.Equal(
			order.Id,
			cancelledEvent.OrderId);
	}

	[Fact]
	public void Cancel_AlreadyCancelledOrder_ShouldDoNothing()
	{
		// Arrange
		var order = Order.Create(
			Guid.NewGuid(),
			CreateAddress(),
			"EUR");

		order.Cancel();

		// Act
		order.Cancel();

		// Assert
		Assert.Equal(
			OrderStatus.Cancelled,
			order.Status);

		Assert.Single(order.DomainEvents);
	}

	[Fact]
	public void AddItem_ToCancelledOrder_ShouldThrow()
	{
		// Arrange
		var order = Order.Create(
			Guid.NewGuid(),
			CreateAddress(),
			"EUR");

		order.Cancel();

		// Act & Assert
		Assert.Throws<DomainException>(
			() => order.AddItem(
				Guid.NewGuid(),
				Euros(100m),
				1));
	}

	[Fact]
	public void RemoveItem_FromCancelledOrder_ShouldThrow()
	{
		// Arrange
		var order = Order.Create(
			Guid.NewGuid(),
			CreateAddress(),
			"EUR");

		var productId = Guid.NewGuid();

		order.AddItem(
			productId,
			Euros(100m),
			1);

		order.Cancel();

		// Act & Assert
		Assert.Throws<DomainException>(
			() => order.RemoveItem(productId));
	}
}