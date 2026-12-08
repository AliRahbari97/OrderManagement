using OrderManagement.Domain.Entities.Orders;
using OrderManagement.Domain.Enums;
using OrderManagement.Domain.Events;
using OrderManagement.Domain.ValueObjects;

namespace OrderManagement.Domain.Tests.Orders;

public class OrderTests
{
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
			CreateAddress());

		//haaa haaa
		
		// Assert
		Assert.NotEqual(Guid.Empty, order.Id);
		Assert.Equal(customerId, order.CustomerId);
		Assert.Equal(OrderStatus.Pending, order.Status);
		Assert.Empty(order.Items);
		Assert.Equal(0m, order.TotalAmount);
		Assert.Empty(order.DomainEvents);
	}
	[Fact]
	public void Create_WithEmptyCustomerId_ShouldThrow()
	{
		// Act & Assert
		Assert.Throws<ArgumentException>(
			() => Order.Create(
				Guid.Empty,
				CreateAddress()));
	}

	[Fact]
	public void AddItem_ShouldAddItemToOrder()
	{
		// Arrange
		var order = Order.Create(
			Guid.NewGuid(),
			CreateAddress());

		var productId = Guid.NewGuid();

		// Act
		order.AddItem(
			productId,
			100m,
			2);

		// Assert
		var item = Assert.Single(order.Items);

		Assert.Equal(productId, item.ProductId);
		Assert.Equal(100m, item.UnitPrice);
		Assert.Equal(2, item.Quantity);
		Assert.Equal(200m, item.Total);
		Assert.Equal(200m, order.TotalAmount);
	}

	[Fact]
	public void AddItem_WithInvalidProductId_ShouldThrow()
	{
		// Arrange
		var order = Order.Create(
			Guid.NewGuid(),
			CreateAddress());

		// Act & Assert
		Assert.Throws<ArgumentException>(
			() => order.AddItem(
				Guid.Empty,
				100m,
				1));
	}

	[Fact]
	public void AddItem_WithNegativePrice_ShouldThrow()
	{
		// Arrange
		var order = Order.Create(
			Guid.NewGuid(),
			CreateAddress());

		// Act & Assert
		Assert.Throws<ArgumentException>(
			() => order.AddItem(
				Guid.NewGuid(),
				-10m,
				1));
	}

	[Fact]
	public void AddItem_WithZeroQuantity_ShouldThrow()
	{
		// Arrange
		var order = Order.Create(
			Guid.NewGuid(),
			CreateAddress());

		// Act & Assert
		Assert.Throws<ArgumentException>(
			() => order.AddItem(
				Guid.NewGuid(),
				100m,
				0));
	}

	[Fact]
	public void AddItem_WithNegativeQuantity_ShouldThrow()
	{
		// Arrange
		var order = Order.Create(
			Guid.NewGuid(),
			CreateAddress());

		// Act & Assert
		Assert.Throws<ArgumentException>(
			() => order.AddItem(
				Guid.NewGuid(),
				100m,
				-1));
	}

	[Fact]
	public void RemoveItem_ShouldRemoveItemFromOrder()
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

		// Act
		order.RemoveItem(productId);

		// Assert
		Assert.Empty(order.Items);
		Assert.Equal(0m, order.TotalAmount);
	}

	[Fact]
	public void RemoveItem_WithNonExistingProduct_ShouldThrow()
	{
		// Arrange
		var order = Order.Create(
			Guid.NewGuid(),
			CreateAddress());

		// Act & Assert
		Assert.Throws<InvalidOperationException>(
			() => order.RemoveItem(Guid.NewGuid()));
	}

	[Fact]
	public void Confirm_WithoutItems_ShouldThrow()
	{
		// Arrange
		var order = Order.Create(
			Guid.NewGuid(),
			CreateAddress());

		// Act & Assert
		Assert.Throws<InvalidOperationException>(
			() => order.Confirm());

		Assert.Empty(order.DomainEvents);
	}

	[Fact]
	public void Confirm_WithItems_ShouldChangeStatusToConfirmed()
	{
		// Arrange
		var order = Order.Create(
			Guid.NewGuid(),
			CreateAddress());

		order.AddItem(
			Guid.NewGuid(),
			100m,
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
			CreateAddress());

		order.AddItem(
			Guid.NewGuid(),
			100m,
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
			CreateAddress());

		order.AddItem(
			Guid.NewGuid(),
			100m,
			1);

		order.Confirm();

		// Act & Assert
		Assert.Throws<InvalidOperationException>(
			() => order.Confirm());

		Assert.Single(order.DomainEvents);
	}

	[Fact]
	public void AddItem_ToConfirmedOrder_ShouldThrow()
	{
		// Arrange
		var order = Order.Create(
			Guid.NewGuid(),
			CreateAddress());

		order.AddItem(
			Guid.NewGuid(),
			100m,
			1);

		order.Confirm();

		// Act & Assert
		Assert.Throws<InvalidOperationException>(
			() => order.AddItem(
				Guid.NewGuid(),
				200m,
				1));
	}

	[Fact]
	public void RemoveItem_FromConfirmedOrder_ShouldThrow()
	{
		// Arrange
		var order = Order.Create(
			Guid.NewGuid(),
			CreateAddress());

		var productId = Guid.NewGuid();

		order.AddItem(
			productId,
			100m,
			1);

		order.Confirm();

		// Act & Assert
		Assert.Throws<InvalidOperationException>(
			() => order.RemoveItem(productId));
	}

	[Fact]
	public void Cancel_PendingOrder_ShouldChangeStatusToCancelled()
	{
		// Arrange
		var order = Order.Create(
			Guid.NewGuid(),
			CreateAddress());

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
			CreateAddress());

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
			CreateAddress());

		order.AddItem(
			Guid.NewGuid(),
			100m,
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
			CreateAddress());

		order.AddItem(
			Guid.NewGuid(),
			100m,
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
			CreateAddress());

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
			CreateAddress());

		order.Cancel();

		// Act & Assert
		Assert.Throws<InvalidOperationException>(
			() => order.AddItem(
				Guid.NewGuid(),
				100m,
				1));
	}

	[Fact]
	public void RemoveItem_FromCancelledOrder_ShouldThrow()
	{
		// Arrange
		var order = Order.Create(
			Guid.NewGuid(),
			CreateAddress());

		var productId = Guid.NewGuid();

		order.AddItem(
			productId,
			100m,
			1);

		order.Cancel();

		// Act & Assert
		Assert.Throws<InvalidOperationException>(
			() => order.RemoveItem(productId));
	}
}