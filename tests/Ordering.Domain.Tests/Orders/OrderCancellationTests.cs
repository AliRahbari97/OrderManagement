using BuildingBlocks.Domain;
using Ordering.Domain.Entities.Orders;
using Ordering.Domain.Enums;
using Ordering.Domain.Events;
using static Ordering.Domain.Tests.Orders.OrderTestData;

namespace Ordering.Domain.Tests.Orders;

public class OrderCancellationTests
{
	public static TheoryData<Func<Order>> CancellableOrders => new()
	{
		CreateDraft,
		() => CreatePlaced(),
		() => CreateConfirmed()
	};

	[Theory]
	[MemberData(nameof(CancellableOrders))]
	public void Cancel_ShouldChangeStatusToCancelled(Func<Order> createOrder)
	{
		var order = createOrder();

		order.Cancel();

		Assert.Equal(OrderStatus.Cancelled, order.Status);

		var cancelledEvent = Assert.IsType<OrderCancelledDomainEvent>(
			order.DomainEvents.Last());

		Assert.Equal(order.Id, cancelledEvent.OrderId);
	}

	[Fact]
	public void Cancel_ConfirmedOrder_ShouldReportItWasConfirmed()
	{
		var order = CreateConfirmed();

		order.Cancel();

		var cancelledEvent = Assert.IsType<OrderCancelledDomainEvent>(
			order.DomainEvents.Last());

		Assert.True(cancelledEvent.WasConfirmed);
	}

	[Fact]
	public void Cancel_PlacedOrder_ShouldReportItWasNotConfirmed()
	{
		var order = CreatePlaced();

		order.Cancel();

		var cancelledEvent = Assert.IsType<OrderCancelledDomainEvent>(
			order.DomainEvents.Last());

		Assert.False(cancelledEvent.WasConfirmed);
	}

	[Fact]
	public void Cancel_AlreadyCancelledOrder_ShouldDoNothing()
	{
		var order = CreateDraft();

		order.Cancel();
		order.Cancel();

		Assert.Equal(OrderStatus.Cancelled, order.Status);
		Assert.Single(order.DomainEvents);
	}

	[Fact]
	public void Cancel_RejectedOrder_ShouldThrow()
	{
		var order = CreateRejected();

		Assert.Throws<DomainException>(
			() => order.Cancel());
	}
}
