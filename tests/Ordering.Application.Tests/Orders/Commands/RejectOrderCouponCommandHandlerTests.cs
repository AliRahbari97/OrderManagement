using Ordering.Application.Exceptions;
using Ordering.Application.Orders.Commands;
using Ordering.Application.Tests.Fakes;
using Ordering.Domain.Enums;

namespace Ordering.Application.Tests.Orders.Commands;

public class RejectOrderCouponCommandHandlerTests
{
	private readonly FakeOrderRepository _repository = new();

	[Fact]
	public async Task Handle_ShouldRejectOrder()
	{
		var order = OrderTestData.CreatePlacedOrder(_repository, "EXPIRED");
		var handler = new RejectOrderCouponCommandHandler(_repository);

		await handler.Handle(new RejectOrderCouponCommand(
			order.Id,
			"Coupon expired."));

		Assert.Equal(OrderStatus.Rejected, order.Status);
		Assert.Equal("Coupon expired.", order.RejectionReason);
		Assert.Equal(1, _repository.SaveCount);
	}

	[Fact]
	public async Task Handle_ShouldThrow_WhenOrderDoesNotExist()
	{
		var handler = new RejectOrderCouponCommandHandler(_repository);

		await Assert.ThrowsAsync<OrderNotFoundException>(
			() => handler.Handle(new RejectOrderCouponCommand(
				Guid.NewGuid(),
				"Coupon expired.")));
	}
}
