using OrderManagement.Application.Orders.Commands;
using OrderManagement.Application.Tests.Fakes;
using OrderManagement.Domain.Enums;

namespace OrderManagement.Application.Tests.Orders.Commands;

public class CreateOrderCommandHandlerTests
{
	[Fact]
	public async Task Handle_ShouldCreateOrder()
	{
		// Arrange
		var customerId = Guid.NewGuid();

		var command = new CreateOrderCommand(
			customerId,
			"Iran",
			"Tehran",
			"Valiasr Street",
			"1234567890");

		var repository = new FakeOrderRepository();

		var handler = new CreateOrderCommandHandler(repository);

		// Act
		var order = await handler.Handle(command);

		// Assert
		Assert.NotEqual(Guid.Empty, order.Id);
		Assert.Equal(customerId, order.CustomerId);
		Assert.Equal(OrderStatus.Pending, order.Status);

		Assert.Equal("Iran", order.ShippingAddress.Country);
		Assert.Equal("Tehran", order.ShippingAddress.City);
		Assert.Equal("Valiasr Street", order.ShippingAddress.Street);
		Assert.Equal("1234567890", order.ShippingAddress.PostalCode);

		Assert.Empty(order.Items);
		Assert.Equal(0m, order.TotalAmount);

		Assert.Single(repository.Orders);
		Assert.Equal(order.Id, repository.Orders[0].Id);
	}
}