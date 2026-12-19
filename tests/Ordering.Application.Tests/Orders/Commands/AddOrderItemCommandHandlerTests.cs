using Ordering.Application.Exceptions;
using Ordering.Application.Orders.Commands;
using Ordering.Application.Tests.Fakes;

namespace Ordering.Application.Tests.Orders.Commands;

public class AddOrderItemCommandHandlerTests
{
	private readonly FakeOrderRepository _repository = new();

	[Fact]
	public async Task Handle_ShouldAddItemToOrder()
	{
		var order = OrderTestData.CreateOrder(_repository);
		var productId = Guid.NewGuid();
		var handler = new AddOrderItemCommandHandler(_repository);

		await handler.Handle(new AddOrderItemCommand(
			order.Id,
			productId,
			100m,
			"EUR",
			2));

		var item = Assert.Single(order.Items);

		Assert.Equal(productId, item.ProductId);
		Assert.Equal(OrderTestData.Euros(100m), item.UnitPrice);
		Assert.Equal(2, item.Quantity);
		Assert.Equal(OrderTestData.Euros(200m), order.Subtotal);
	}

	[Fact]
	public async Task Handle_ShouldThrow_WhenOrderDoesNotExist()
	{
		var handler = new AddOrderItemCommandHandler(_repository);

		await Assert.ThrowsAsync<OrderNotFoundException>(
			() => handler.Handle(new AddOrderItemCommand(
				Guid.NewGuid(),
				Guid.NewGuid(),
				100m,
				"EUR",
				2)));

	}
}
