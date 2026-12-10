using Ordering.Domain.Entities.Orders;
using Ordering.Domain.ValueObjects;

namespace Ordering.Application.Tests.Fakes;

public static class OrderTestData
{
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
			CreateAddress());

		repository.Orders.Add(order);

		return order;
	}
}
