using BuildingBlocks.Domain;
using Ordering.Domain.Entities.Orders;
using Ordering.Domain.ValueObjects;

namespace Ordering.Domain.Tests.Orders;

internal static class OrderTestData
{
	public static Money Euros(decimal amount)
	{
		return Money.Create(amount, "EUR");
	}

	public static Address CreateAddress()
	{
		return Address.Create(
			"Germany",
			"Berlin",
			"Main Street 1",
			"10115");
	}

	public static Order CreateDraft()
	{
		return Order.Create(
			Guid.NewGuid(),
			CreateAddress(),
			"EUR");
	}

	public static Order CreateDraftWithItem(decimal unitPrice = 100m)
	{
		var order = CreateDraft();

		order.AddItem(
			Guid.NewGuid(),
			Euros(unitPrice),
			1);

		return order;
	}

	public static Order CreatePlaced(string? couponCode = null)
	{
		var order = CreateDraftWithItem();

		order.Place(couponCode);

		return order;
	}

	public static Order CreateConfirmed(decimal discount = 0m)
	{
		var order = CreatePlaced();

		order.ApplyDiscount(AppliedDiscount.Create(
			Euros(discount),
			null,
			"Test discount"));

		return order;
	}

	public static Order CreateRejected()
	{
		var order = CreatePlaced("SUMMER");

		order.RejectCoupon("Coupon expired.");

		return order;
	}
}
