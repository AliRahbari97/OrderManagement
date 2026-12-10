using Ordering.Application.Exceptions;
using Ordering.Application.Orders.Commands;
using Ordering.Application.Tests.Fakes;
using Ordering.Domain.Enums;
using Ordering.Domain.Events;

namespace Ordering.Application.Tests.Orders.Commands;

public class ConfirmOrderCommandHandlerTests
{
	private readonly FakeOrderRepository _repository = new();

	[Fact]
	public async Task Handle_ShouldConfirmOrder()
	{
		var order = OrderTestData.CreateOrder(_repository);

		order.AddItem(
			Guid.NewGuid(),
			OrderTestData.Euros(100m),
			2);

		var handler = new ConfirmOrderCommandHandler(_repository);

		await handler.Handle(new ConfirmOrderCommand(order.Id));

		Assert.Equal(OrderStatus.Confirmed, order.Status);
		Assert.IsType<OrderConfirmedDomainEvent>(Assert.Single(order.DomainEvents));
		Assert.Equal(1, _repository.SaveCount);
	}

	[Fact]
	public async Task Handle_ShouldThrow_WhenOrderDoesNotExist()
	{
		var handler = new ConfirmOrderCommandHandler(_repository);

		await Assert.ThrowsAsync<OrderNotFoundException>(
			() => handler.Handle(new ConfirmOrderCommand(Guid.NewGuid())));
	}
}
