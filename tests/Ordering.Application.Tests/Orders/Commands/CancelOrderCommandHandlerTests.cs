using Ordering.Application.Exceptions;
using Ordering.Application.Orders.Commands;
using Ordering.Application.Tests.Fakes;
using Ordering.Domain.Enums;
using Ordering.Domain.Events;

namespace Ordering.Application.Tests.Orders.Commands;

public class CancelOrderCommandHandlerTests
{
	private readonly FakeOrderRepository _repository = new();

	[Fact]
	public async Task Handle_ShouldCancelOrder()
	{
		var order = OrderTestData.CreateOrder(_repository);
		var handler = new CancelOrderCommandHandler(_repository);

		await handler.Handle(new CancelOrderCommand(order.Id));

		Assert.Equal(OrderStatus.Cancelled, order.Status);
		Assert.IsType<OrderCancelledDomainEvent>(Assert.Single(order.DomainEvents));
		Assert.Equal(1, _repository.SaveCount);
	}

	[Fact]
	public async Task Handle_ShouldThrow_WhenOrderDoesNotExist()
	{
		var handler = new CancelOrderCommandHandler(_repository);

		await Assert.ThrowsAsync<OrderNotFoundException>(
			() => handler.Handle(new CancelOrderCommand(Guid.NewGuid())));
	}
}
