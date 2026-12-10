using Ordering.Application.Exceptions;
using Ordering.Application.Orders.Commands;
using Ordering.Application.Tests.Fakes;
using Ordering.Domain.Enums;
using Ordering.Domain.Events;

namespace Ordering.Application.Tests.Orders.Commands;

public class PlaceOrderCommandHandlerTests
{
	private readonly FakeOrderRepository _repository = new();

	[Fact]
	public async Task Handle_ShouldPlaceOrder()
	{
		var order = OrderTestData.CreateOrder(_repository);

		order.AddItem(
			Guid.NewGuid(),
			OrderTestData.Euros(100m),
			1);

		var handler = new PlaceOrderCommandHandler(_repository);

		await handler.Handle(new PlaceOrderCommand(
			order.Id,
			"summer10"));

		Assert.Equal(OrderStatus.Placed, order.Status);
		Assert.Equal("SUMMER10", order.CouponCode);
		Assert.IsType<OrderPlacedDomainEvent>(Assert.Single(order.DomainEvents));
		Assert.Equal(1, _repository.SaveCount);
	}

	[Fact]
	public async Task Handle_ShouldThrow_WhenOrderDoesNotExist()
	{
		var handler = new PlaceOrderCommandHandler(_repository);

		await Assert.ThrowsAsync<OrderNotFoundException>(
			() => handler.Handle(new PlaceOrderCommand(
				Guid.NewGuid(),
				null)));
	}
}
