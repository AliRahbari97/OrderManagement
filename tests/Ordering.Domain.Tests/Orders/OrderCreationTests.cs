using Ordering.Domain.Entities.Orders;
using Ordering.Domain.Enums;
using static Ordering.Domain.Tests.Orders.OrderTestData;

namespace Ordering.Domain.Tests.Orders;

public class OrderCreationTests
{
	[Fact]
	public void Create_ShouldCreateDraftOrder()
	{
		var customerId = Guid.NewGuid();

		var order = Order.Create(
			customerId,
			CreateAddress(),
			"eur");

		Assert.NotEqual(Guid.Empty, order.Id);
		Assert.Equal(customerId, order.CustomerId);
		Assert.Equal(OrderStatus.Draft, order.Status);
		Assert.Equal("EUR", order.Currency);
		Assert.Empty(order.Items);
		Assert.Equal(Euros(0m), order.Total);
		Assert.Empty(order.DomainEvents);
	}

	[Fact]
	public void Create_WithEmptyCustomerId_ShouldThrow()
	{
		Assert.Throws<ArgumentException>(
			() => Order.Create(
				Guid.Empty,
				CreateAddress(),
				"EUR"));
	}

	[Fact]
	public void Create_WithInvalidCurrency_ShouldThrow()
	{
		Assert.Throws<ArgumentException>(
			() => Order.Create(
				Guid.NewGuid(),
				CreateAddress(),
				"EURO"));
	}
}
