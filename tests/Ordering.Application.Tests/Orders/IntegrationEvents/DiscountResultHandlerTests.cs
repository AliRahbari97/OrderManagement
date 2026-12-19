using BuildingBlocks.Application.Commands;
using BuildingBlocks.Contracts.Discount;
using BuildingBlocks.Messaging;
using Ordering.Application.Orders.Commands;
using Ordering.Application.Orders.IntegrationEvents;

namespace Ordering.Application.Tests.Orders.IntegrationEvents;

public class DiscountResultHandlerTests
{
	private static readonly IncomingMessageContext Context = new(
		"message-1",
		"test",
		null,
		false);

	[Fact]
	public async Task DiscountApplied_ShouldSendApplyOrderDiscountCommand()
	{
		var commandHandler = new CapturingHandler<ApplyOrderDiscountCommand>();
		var handler = new DiscountAppliedHandler(commandHandler);
		var orderId = Guid.NewGuid();

		await handler.HandleAsync(
			new DiscountAppliedV1(orderId, 15m, "EUR", "SUMMER10", "15% off"),
			Context);

		Assert.Equal(
			new ApplyOrderDiscountCommand(orderId, 15m, "EUR", "SUMMER10", "15% off"),
			commandHandler.Received);
	}

	[Fact]
	public async Task CouponRejected_ShouldSendRejectOrderCouponCommand()
	{
		var commandHandler = new CapturingHandler<RejectOrderCouponCommand>();
		var handler = new CouponRejectedHandler(commandHandler);
		var orderId = Guid.NewGuid();

		await handler.HandleAsync(
			new CouponRejectedV1(orderId, "EXPIRED", "Coupon expired."),
			Context);

		Assert.Equal(
			new RejectOrderCouponCommand(orderId, "Coupon expired."),
			commandHandler.Received);
	}

	private sealed class CapturingHandler<TCommand> : ICommandHandler<TCommand>
	{
		public TCommand? Received { get; private set; }

		public Task Handle(
			TCommand command,
			CancellationToken cancellationToken = default)
		{
			Received = command;

			return Task.CompletedTask;
		}
	}
}
