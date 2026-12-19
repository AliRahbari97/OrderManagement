using BuildingBlocks.Domain;
using Ordering.Domain.Entities.Orders;
using Ordering.Domain.ValueObjects;

namespace Ordering.Application.Tests.Fakes;

public static class OrderTestData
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

	public static Order CreateOrder(
		FakeOrderRepository repository)
	{
		var order = Order.Create(
			Guid.NewGuid(),
			CreateAddress(),
			"EUR");

		repository.Orders.Add(order);

		return order;
	}

	public static Order CreatePlacedOrder(
		FakeOrderRepository repository,
		string? couponCode = null)
	{
		var order = CreateOrder(repository);

		order.AddItem(
			Guid.NewGuid(),
			Euros(100m),
			1);

		order.Place(couponCode);

		return order;
	}
}
