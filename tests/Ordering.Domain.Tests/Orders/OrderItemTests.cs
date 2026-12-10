using BuildingBlocks.Domain;
using static Ordering.Domain.Tests.Orders.OrderTestData;

namespace Ordering.Domain.Tests.Orders;

public class OrderItemTests
{
	[Fact]
	public void AddItem_ShouldAddItemToOrder()
	{
		var order = CreateDraft();
		var productId = Guid.NewGuid();

		order.AddItem(
			productId,
			Euros(100m),
			2);

		var item = Assert.Single(order.Items);

		Assert.Equal(productId, item.ProductId);
		Assert.Equal(Euros(100m), item.UnitPrice);
		Assert.Equal(2, item.Quantity);
		Assert.Equal(Euros(200m), item.Total);
		Assert.Equal(Euros(200m), order.Subtotal);
	}

	[Fact]
	public void AddItem_SameProductTwice_ShouldMergeQuantity()
	{
		var order = CreateDraft();
		var productId = Guid.NewGuid();

		order.AddItem(productId, Euros(100m), 2);
		order.AddItem(productId, Euros(100m), 3);

		var item = Assert.Single(order.Items);

		Assert.Equal(5, item.Quantity);
		Assert.Equal(Euros(500m), order.Subtotal);
	}

	[Fact]
	public void AddItem_SameProductWithDifferentPrice_ShouldThrow()
	{
		var order = CreateDraft();
		var productId = Guid.NewGuid();

		order.AddItem(productId, Euros(100m), 1);

		Assert.Throws<DomainException>(
			() => order.AddItem(productId, Euros(90m), 1));
	}

	[Fact]
	public void AddItem_WithDifferentCurrency_ShouldThrow()
	{
		var order = CreateDraft();

		Assert.Throws<DomainException>(
			() => order.AddItem(
				Guid.NewGuid(),
				Money.Create(100m, "USD"),
				1));
	}

	[Fact]
	public void AddItem_WithEmptyProductId_ShouldThrow()
	{
		var order = CreateDraft();

		Assert.Throws<ArgumentException>(
			() => order.AddItem(
				Guid.Empty,
				Euros(100m),
				1));
	}

	[Theory]
	[InlineData(0)]
	[InlineData(-1)]
	public void AddItem_WithInvalidQuantity_ShouldThrow(int quantity)
	{
		var order = CreateDraft();

		Assert.Throws<ArgumentException>(
			() => order.AddItem(
				Guid.NewGuid(),
				Euros(100m),
				quantity));
	}

	[Fact]
	public void RemoveItem_ShouldRemoveItemFromOrder()
	{
		var order = CreateDraft();
		var productId = Guid.NewGuid();

		order.AddItem(productId, Euros(100m), 2);
		order.RemoveItem(productId);

		Assert.Empty(order.Items);
		Assert.Equal(Euros(0m), order.Subtotal);
	}

	[Fact]
	public void RemoveItem_WithNonExistingProduct_ShouldThrow()
	{
		var order = CreateDraft();

		Assert.Throws<DomainException>(
			() => order.RemoveItem(Guid.NewGuid()));
	}

	[Fact]
	public void AddItem_ToPlacedOrder_ShouldThrow()
	{
		var order = CreatePlaced();

		Assert.Throws<DomainException>(
			() => order.AddItem(
				Guid.NewGuid(),
				Euros(100m),
				1));
	}

	[Fact]
	public void RemoveItem_FromPlacedOrder_ShouldThrow()
	{
		var order = CreatePlaced();
		var productId = order.Items.First().ProductId;

		Assert.Throws<DomainException>(
			() => order.RemoveItem(productId));
	}

	[Fact]
	public void AddItem_ToCancelledOrder_ShouldThrow()
	{
		var order = CreateDraft();

		order.Cancel();

		Assert.Throws<DomainException>(
			() => order.AddItem(
				Guid.NewGuid(),
				Euros(100m),
				1));
	}
}
