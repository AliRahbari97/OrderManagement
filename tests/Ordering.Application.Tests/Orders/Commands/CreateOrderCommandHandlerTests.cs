using Ordering.Application.Orders.Commands;
using Ordering.Application.Tests.Fakes;
using Ordering.Domain.Enums;

namespace Ordering.Application.Tests.Orders.Commands;

public class CreateOrderCommandHandlerTests
{
	[Fact]
	public async Task Handle_ShouldCreateOrder()
	{
		var customerId = Guid.NewGuid();
		var repository = new FakeOrderRepository();
		var handler = new CreateOrderCommandHandler(repository);

		var orderId = await handler.Handle(new CreateOrderCommand(
			customerId,
			"EUR",
			"Iran",
			"Tehran",
			"Valiasr Street",
			"1234567890"));

		var order = Assert.Single(repository.Orders);

		Assert.Equal(orderId, order.Id);
		Assert.Equal(customerId, order.CustomerId);
		Assert.Equal("EUR", order.Currency);
		Assert.Equal(OrderStatus.Pending, order.Status);
		Assert.Equal("Iran", order.ShippingAddress.Country);
		Assert.Equal("Tehran", order.ShippingAddress.City);
		Assert.Equal("Valiasr Street", order.ShippingAddress.Street);
		Assert.Equal("1234567890", order.ShippingAddress.PostalCode);
		Assert.Empty(order.Items);
	}
}
