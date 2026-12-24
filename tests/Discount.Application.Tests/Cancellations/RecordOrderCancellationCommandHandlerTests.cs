using BuildingBlocks.Application.Commands;
using BuildingBlocks.Contracts.Ordering;
using BuildingBlocks.Messaging;
using Discount.Application.Cancellations.Commands;
using Discount.Application.Cancellations.IntegrationEvents;
using Discount.Application.Evaluations.Commands;
using Discount.Application.Tests.Fakes;
using Discount.Domain.Enums;
using static Discount.Application.Tests.TestData;

namespace Discount.Application.Tests.Cancellations;

public class RecordOrderCancellationCommandHandlerTests
{
	private readonly FakeOrderCancellationRepository _cancellations = new();
	private readonly FakeCouponRedemptionRepository _redemptions = new();
	private readonly FakeCouponRepository _coupons = new();
	private readonly FakeDiscountEvaluationRepository _evaluations = new();
	private readonly FakeTransactionLock _orderLock = new();
	private readonly FixedTimeProvider _timeProvider = new(Now);

	[Fact]
	public async Task CancelledOrderWithCoupon_ShouldReleaseTheRedemption()
	{
		var coupon = Coupon(maxRedemptions: 1);
		_coupons.Coupons.Add(coupon);
		var orderId = Guid.NewGuid();
		var customerId = Guid.NewGuid();
		await Evaluate(orderId, customerId, "SUMMER10");

		await Cancel(orderId, customerId);

		var redemption = Assert.Single(_redemptions.Redemptions);
		Assert.Equal(RedemptionStatus.Released, redemption.Status);
		Assert.Equal(0, coupon.RedemptionCount);

		var cancellation = Assert.Single(_cancellations.Cancellations);
		Assert.Equal(redemption.Id, cancellation.ReleasedRedemptionId);
	}

	[Fact]
	public async Task ReleasedCoupon_ShouldBeUsableAgainByTheSameCustomer()
	{
		_coupons.Coupons.Add(Coupon(maxRedemptionsPerCustomer: 1));
		var customerId = Guid.NewGuid();
		var cancelledOrderId = Guid.NewGuid();
		await Evaluate(cancelledOrderId, customerId, "SUMMER10");
		await Cancel(cancelledOrderId, customerId);

		await Evaluate(Guid.NewGuid(), customerId, "SUMMER10");

		Assert.Equal(EvaluationOutcome.Applied, _evaluations.Evaluations[1].Outcome);
	}

	[Fact]
	public async Task CancelledOrderWithoutCoupon_ShouldOnlyRecordTheCancellation()
	{
		var orderId = Guid.NewGuid();
		await Evaluate(orderId, Guid.NewGuid(), null);

		await Cancel(orderId, Guid.NewGuid());

		Assert.Null(Assert.Single(_cancellations.Cancellations).ReleasedRedemptionId);
	}

	[Fact]
	public async Task SameCancellationTwice_ShouldReleaseOnlyOnce()
	{
		var coupon = Coupon();
		_coupons.Coupons.Add(coupon);
		var kept = Guid.NewGuid();
		var cancelled = Guid.NewGuid();
		await Evaluate(kept, Guid.NewGuid(), "SUMMER10");
		await Evaluate(cancelled, Guid.NewGuid(), "SUMMER10");

		await Cancel(cancelled, Guid.NewGuid());
		await Cancel(cancelled, Guid.NewGuid());

		Assert.Equal(1, coupon.RedemptionCount);
		Assert.Single(_cancellations.Cancellations);
	}

	[Fact]
	public async Task CancellationBeforeOrderPlaced_ShouldStopTheLateEvaluation()
	{
		var coupon = Coupon();
		_coupons.Coupons.Add(coupon);
		var orderId = Guid.NewGuid();

		await Cancel(orderId, Guid.NewGuid());
		await Evaluate(orderId, Guid.NewGuid(), "SUMMER10");

		Assert.Equal(0, coupon.RedemptionCount);
		Assert.Empty(_redemptions.Redemptions);
		Assert.Empty(_evaluations.Evaluations);
	}

	[Fact]
	public async Task ShouldTakeTheOrderLock()
	{
		var orderId = Guid.NewGuid();

		await Cancel(orderId, Guid.NewGuid());

		Assert.Equal(orderId, Assert.Single(_orderLock.AcquiredKeys));
	}

	[Fact]
	public async Task OrderCancelledHandler_ShouldSendTheCommand()
	{
		var commandHandler = new CapturingHandler();
		var cancelled = new OrderCancelledV1(Guid.NewGuid(), Guid.NewGuid(), WasConfirmed: false);

		await new OrderCancelledHandler(commandHandler).HandleAsync(
			cancelled,
			new IncomingMessageContext("message-1", OrderCancelledV1.EventName, null, false));

		Assert.Equal(new RecordOrderCancellationCommand(cancelled.OrderId, cancelled.CustomerId), commandHandler.Received);
	}

	private Task Evaluate(Guid orderId, Guid customerId, string? couponCode)
	{
		return new EvaluateOrderDiscountCommandHandler(
				_evaluations,
				_coupons,
				_redemptions,
				new FakePromotionRepository(),
				_cancellations,
				_orderLock,
				_timeProvider)
			.Handle(new EvaluateOrderDiscountCommand(orderId, customerId, 200m, "EUR", couponCode));
	}

	private Task Cancel(Guid orderId, Guid customerId)
	{
		return new RecordOrderCancellationCommandHandler(
				_cancellations,
				_redemptions,
				_coupons,
				_orderLock,
				_timeProvider)
			.Handle(new RecordOrderCancellationCommand(orderId, customerId));
	}

	private sealed class CapturingHandler : ICommandHandler<RecordOrderCancellationCommand>
	{
		public RecordOrderCancellationCommand? Received { get; private set; }

		public Task Handle(RecordOrderCancellationCommand command, CancellationToken cancellationToken = default)
		{
			Received = command;

			return Task.CompletedTask;
		}
	}
}
