using Ordering.Application.Exceptions;
using Ordering.Application.Orders.Commands;
using Ordering.Application.Tests.Fakes;

namespace Ordering.Application.Tests.Orders.Commands;

public class RemoveOrderItemCommandHandlerTests
{
	private readonly FakeOrderRepository _repository = new();

	[Fact]
	public async Task Handle_ShouldRemoveItemFromOrder()
	{
		var order = OrderTestData.CreateOrder(_repository);
		var productId = Guid.NewGuid();

		order.AddItem(
			productId,
			OrderTestData.Euros(100m),
			2);

		var handler = new RemoveOrderItemCommandHandler(_repository);

		await handler.Handle(new RemoveOrderItemCommand(
			order.Id,
			productId));

		Assert.Empty(order.Items);
		Assert.Equal(1, _repository.SaveCount);
	}

	[Fact]
	public async Task Handle_ShouldThrow_WhenOrderDoesNotExist()
	{
		var handler = new RemoveOrderItemCommandHandler(_repository);

		await Assert.ThrowsAsync<OrderNotFoundException>(
			() => handler.Handle(new RemoveOrderItemCommand(
				Guid.NewGuid(),
				Guid.NewGuid())));

		Assert.Equal(0, _repository.SaveCount);
	}
}
