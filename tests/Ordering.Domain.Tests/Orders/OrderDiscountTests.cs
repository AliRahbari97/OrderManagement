using BuildingBlocks.Domain;
using Ordering.Domain.Enums;
using Ordering.Domain.Events;
using Ordering.Domain.ValueObjects;
using static Ordering.Domain.Tests.Orders.OrderTestData;

namespace Ordering.Domain.Tests.Orders;

public class OrderDiscountTests
{
	[Fact]
	public void ApplyDiscount_ShouldConfirmOrderWithDiscount()
	{
		var order = CreatePlaced("SUMMER10");

		order.ApplyDiscount(AppliedDiscount.Create(
			Euros(10m),
			"SUMMER10",
			"10% summer sale"));

		Assert.Equal(OrderStatus.Confirmed, order.Status);
		Assert.Equal(Euros(100m), order.Subtotal);
		Assert.Equal(Euros(10m), order.Discount);
		Assert.Equal(Euros(90m), order.Total);
	}

	[Fact]
	public void ApplyDiscount_ShouldRaiseOrderConfirmedDomainEvent()
	{
		var order = CreatePlaced();

		order.ApplyDiscount(AppliedDiscount.None("EUR"));

		var confirmedEvent = Assert.IsType<OrderConfirmedDomainEvent>(
			order.DomainEvents.Last());

		Assert.Equal(order.Id, confirmedEvent.OrderId);
		Assert.Equal(Euros(100m), order.Total);
	}

	[Fact]
	public void ApplyDiscount_GreaterThanSubtotal_ShouldThrow()
	{
		var order = CreatePlaced();

		Assert.Throws<DomainException>(
			() => order.ApplyDiscount(AppliedDiscount.Create(
				Euros(150m),
				null,
				"Too generous")));

		Assert.Equal(OrderStatus.Placed, order.Status);
	}

	[Fact]
	public void ApplyDiscount_WithDifferentCurrency_ShouldThrow()
	{
		var order = CreatePlaced();

		Assert.Throws<DomainException>(
			() => order.ApplyDiscount(AppliedDiscount.None("USD")));
	}

	[Fact]
	public void ApplyDiscount_ToDraftOrder_ShouldThrow()
	{
		var order = CreateDraftWithItem();

		Assert.Throws<DomainException>(
			() => order.ApplyDiscount(AppliedDiscount.None("EUR")));
	}

	[Fact]
	public void ApplyDiscount_SameDiscountTwice_ShouldDoNothing()
	{
		var order = CreatePlaced();
		var discount = AppliedDiscount.Create(Euros(5m), null, "Promotion");

		order.ApplyDiscount(discount);
		order.ApplyDiscount(discount);

		Assert.Equal(OrderStatus.Confirmed, order.Status);
		Assert.Single(order.DomainEvents, x => x is OrderConfirmedDomainEvent);
	}

	[Fact]
	public void ApplyDiscount_DifferentDiscountOnConfirmedOrder_ShouldThrow()
	{
		var order = CreateConfirmed(5m);

		Assert.Throws<DomainException>(
			() => order.ApplyDiscount(AppliedDiscount.Create(
				Euros(20m),
				null,
				"Another discount")));
	}

	[Fact]
	public void ApplyDiscount_ToCancelledOrder_ShouldBeIgnored()
	{
		var order = CreatePlaced();

		order.Cancel();
		order.ApplyDiscount(AppliedDiscount.None("EUR"));

		Assert.Equal(OrderStatus.Cancelled, order.Status);
		Assert.Null(order.AppliedDiscount);
	}

	[Fact]
	public void RejectCoupon_ShouldRejectOrder()
	{
		var order = CreatePlaced("EXPIRED");

		order.RejectCoupon("Coupon expired.");

		Assert.Equal(OrderStatus.Rejected, order.Status);
		Assert.Equal("Coupon expired.", order.RejectionReason);

		var rejectedEvent = Assert.IsType<OrderRejectedDomainEvent>(
			order.DomainEvents.Last());

		Assert.Equal("Coupon expired.", rejectedEvent.Reason);
	}

	[Fact]
	public void RejectCoupon_Twice_ShouldDoNothing()
	{
		var order = CreateRejected();

		order.RejectCoupon("Coupon expired.");

		Assert.Single(order.DomainEvents, x => x is OrderRejectedDomainEvent);
	}

	[Fact]
	public void RejectCoupon_ConfirmedOrder_ShouldThrow()
	{
		var order = CreateConfirmed();

		Assert.Throws<DomainException>(
			() => order.RejectCoupon("Coupon expired."));
	}

	[Fact]
	public void RejectCoupon_CancelledOrder_ShouldBeIgnored()
	{
		var order = CreatePlaced("SUMMER");

		order.Cancel();
		order.RejectCoupon("Coupon expired.");

		Assert.Equal(OrderStatus.Cancelled, order.Status);
	}
}
