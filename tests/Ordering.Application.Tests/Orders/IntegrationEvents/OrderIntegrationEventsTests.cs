using System.Text;
using BuildingBlocks.Contracts.Ordering;
using BuildingBlocks.Domain;
using BuildingBlocks.Messaging;
using Ordering.Application.Orders.IntegrationEvents;
using Ordering.Application.Tests.Fakes;
using Ordering.Domain.Entities.Orders;
using Ordering.Domain.ValueObjects;

namespace Ordering.Application.Tests.Orders.IntegrationEvents;

public class OrderIntegrationEventsTests
{
	private static readonly DateTime Now = new(2026, 12, 19, 10, 0, 0, DateTimeKind.Utc);

	private readonly FakeOrderRepository _repository = new();

	[Fact]
	public void OrderPlaced_ShouldMapToOrderPlacedV1WithLines()
	{
		var order = OrderTestData.CreatePlacedOrder(_repository, "summer10");

		var message = MapSingle(order);
		var placed = Read<OrderPlacedV1>(message);

		Assert.Equal(OrderPlacedV1.EventName, message.EventName);
		Assert.Equal(order.Id.ToString(), message.CorrelationId);
		Assert.Equal(Now, message.OccurredOnUtc);
		Assert.Equal(order.Id, placed.OrderId);
		Assert.Equal(order.CustomerId, placed.CustomerId);
		Assert.Equal("EUR", placed.Currency);
		Assert.Equal(100m, placed.Subtotal);
		Assert.Equal("SUMMER10", placed.CouponCode);
		Assert.Single(placed.Lines);
	}

	[Fact]
	public void OrderConfirmed_ShouldCarryDiscountAndTotal()
	{
		var order = OrderTestData.CreatePlacedOrder(_repository, "SUMMER10");

		order.ClearDomainEvents();
		order.ApplyDiscount(AppliedDiscount.Create(
			OrderTestData.Euros(10m),
			"SUMMER10",
			"10% summer sale"));

		var confirmed = Read<OrderConfirmedV1>(MapSingle(order));

		Assert.Equal(100m, confirmed.Subtotal);
		Assert.Equal(10m, confirmed.Discount);
		Assert.Equal(90m, confirmed.Total);
		Assert.Equal("SUMMER10", confirmed.CouponCode);
	}

	[Fact]
	public void OrderRejected_ShouldCarryReason()
	{
		var order = OrderTestData.CreatePlacedOrder(_repository, "EXPIRED");

		order.ClearDomainEvents();
		order.RejectCoupon("Coupon expired.");

		var rejected = Read<OrderRejectedV1>(MapSingle(order));

		Assert.Equal("Coupon expired.", rejected.Reason);
	}

	[Fact]
	public void OrderCancelled_ShouldReportWhetherItWasConfirmed()
	{
		var order = OrderTestData.CreatePlacedOrder(_repository);

		order.ApplyDiscount(AppliedDiscount.None("EUR"));
		order.ClearDomainEvents();
		order.Cancel();

		var cancelled = Read<OrderCancelledV1>(MapSingle(order));

		Assert.True(cancelled.WasConfirmed);
	}

	[Fact]
	public void UnknownDomainEvent_ShouldNotBePublished()
	{
		var order = OrderTestData.CreateOrder(_repository);

		var message = OrderIntegrationEvents.ToOutgoingMessage(
			new UnpublishedDomainEvent(),
			order,
			Now);

		Assert.Null(message);
	}

	private static OutgoingMessage MapSingle(Order order)
	{
		var domainEvent = Assert.Single(order.DomainEvents);

		return OrderIntegrationEvents.ToOutgoingMessage(domainEvent, order, Now)!;
	}

	private static TEvent Read<TEvent>(OutgoingMessage message)
	{
		return MessageSerializer.Deserialize<TEvent>(Encoding.UTF8.GetBytes(message.Payload));
	}

	private sealed record UnpublishedDomainEvent : IDomainEvent;
}
