using BuildingBlocks.Domain;
using Ordering.Domain.Enums;
using Ordering.Domain.Events;
using static Ordering.Domain.Tests.Orders.OrderTestData;

namespace Ordering.Domain.Tests.Orders;

public class OrderPlacementTests
{
	[Fact]
	public void Place_ShouldChangeStatusToPlaced()
	{
		var order = CreateDraftWithItem();

		order.Place(null);

		Assert.Equal(OrderStatus.Placed, order.Status);
		Assert.Null(order.CouponCode);
	}

	[Fact]
	public void Place_ShouldRaiseOrderPlacedDomainEvent()
	{
		var order = CreateDraftWithItem();

		order.Place(null);

		var placedEvent = Assert.IsType<OrderPlacedDomainEvent>(
			Assert.Single(order.DomainEvents));

		Assert.Equal(order.Id, placedEvent.OrderId);
	}

	[Fact]
	public void Place_WithCouponCode_ShouldNormalizeCode()
	{
		var order = CreateDraftWithItem();

		order.Place("  summer10 ");

		Assert.Equal("SUMMER10", order.CouponCode);
	}

	[Fact]
	public void Place_WithBlankCouponCode_ShouldStoreNoCode()
	{
		var order = CreateDraftWithItem();

		order.Place("   ");

		Assert.Null(order.CouponCode);
	}

	[Fact]
	public void Place_WithoutItems_ShouldThrow()
	{
		var order = CreateDraft();

		Assert.Throws<DomainException>(
			() => order.Place(null));

		Assert.Empty(order.DomainEvents);
	}

	[Fact]
	public void Place_AlreadyPlacedOrder_ShouldThrow()
	{
		var order = CreatePlaced();

		Assert.Throws<DomainException>(
			() => order.Place(null));

		Assert.Single(order.DomainEvents);
	}
}
