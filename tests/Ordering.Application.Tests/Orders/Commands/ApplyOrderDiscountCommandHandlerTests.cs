using Ordering.Application.Exceptions;
using Ordering.Application.Orders.Commands;
using Ordering.Application.Tests.Fakes;
using Ordering.Domain.Enums;

namespace Ordering.Application.Tests.Orders.Commands;

public class ApplyOrderDiscountCommandHandlerTests
{
	private readonly FakeOrderRepository _repository = new();

	[Fact]
	public async Task Handle_ShouldConfirmOrderWithDiscount()
	{
		var order = OrderTestData.CreatePlacedOrder(_repository, "SUMMER10");
		var handler = new ApplyOrderDiscountCommandHandler(_repository);

		await handler.Handle(new ApplyOrderDiscountCommand(
			order.Id,
			10m,
			"EUR",
			"SUMMER10",
			"10% summer sale"));

		Assert.Equal(OrderStatus.Confirmed, order.Status);
		Assert.Equal(OrderTestData.Euros(10m), order.Discount);
		Assert.Equal(OrderTestData.Euros(90m), order.Total);
		Assert.Equal("SUMMER10", order.AppliedDiscount!.CouponCode);
		Assert.Equal(1, _repository.SaveCount);
	}

	[Fact]
	public async Task Handle_ShouldThrow_WhenOrderDoesNotExist()
	{
		var handler = new ApplyOrderDiscountCommandHandler(_repository);

		await Assert.ThrowsAsync<OrderNotFoundException>(
			() => handler.Handle(new ApplyOrderDiscountCommand(
				Guid.NewGuid(),
				0m,
				"EUR",
				null,
				"No discount")));
	}
}
