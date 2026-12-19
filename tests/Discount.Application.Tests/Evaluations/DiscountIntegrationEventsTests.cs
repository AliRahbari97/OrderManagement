using System.Text;
using BuildingBlocks.Contracts.Discount;
using BuildingBlocks.Domain;
using BuildingBlocks.Messaging;
using Discount.Application.Evaluations.IntegrationEvents;
using Discount.Domain.Entities.Evaluations;
using Discount.Domain.Services;
using static Discount.Application.Tests.TestData;

namespace Discount.Application.Tests.Evaluations;

public class DiscountIntegrationEventsTests
{
	[Fact]
	public void AppliedCoupon_ShouldMapToDiscountAppliedV1()
	{
		var order = new OrderSnapshot(Guid.NewGuid(), Guid.NewGuid(), Money.Create(200m, "EUR"), "SUMMER10");
		var evaluation = DiscountEvaluation.Record(
			order,
			DiscountCalculator.Decide(order, Coupon(), 0, [], Now),
			Now);

		var message = MapSingle(evaluation);
		var applied = Read<DiscountAppliedV1>(message);

		Assert.Equal(DiscountAppliedV1.EventName, message.EventName);
		Assert.Equal(order.OrderId.ToString(), message.CorrelationId);
		Assert.Equal(Now, message.OccurredOnUtc);
		Assert.Equal(order.OrderId, applied.OrderId);
		Assert.Equal(20m, applied.Amount);
		Assert.Equal("EUR", applied.Currency);
		Assert.Equal("SUMMER10", applied.CouponCode);
		Assert.Equal("Summer sale", applied.Description);
	}

	[Fact]
	public void NoDiscount_ShouldMapToZeroDiscountWithoutCoupon()
	{
		var order = new OrderSnapshot(Guid.NewGuid(), Guid.NewGuid(), Money.Create(20m, "USD"), null);
		var evaluation = DiscountEvaluation.Record(
			order,
			DiscountCalculator.Decide(order, null, 0, [], Now),
			Now);

		var applied = Read<DiscountAppliedV1>(MapSingle(evaluation));

		Assert.Equal(0m, applied.Amount);
		Assert.Equal("USD", applied.Currency);
		Assert.Null(applied.CouponCode);
		Assert.Equal(DiscountDecision.NoDiscountDescription, applied.Description);
	}

	[Fact]
	public void RejectedCoupon_ShouldMapToCouponRejectedV1()
	{
		var order = new OrderSnapshot(Guid.NewGuid(), Guid.NewGuid(), Money.Create(200m, "EUR"), "unknown");
		var evaluation = DiscountEvaluation.Record(
			order,
			DiscountCalculator.Decide(order, null, 0, [], Now),
			Now);

		var message = MapSingle(evaluation);
		var rejected = Read<CouponRejectedV1>(message);

		Assert.Equal(CouponRejectedV1.EventName, message.EventName);
		Assert.Equal(order.OrderId, rejected.OrderId);
		Assert.Equal("UNKNOWN", rejected.CouponCode);
		Assert.Equal("Coupon 'UNKNOWN' does not exist.", rejected.Reason);
	}

	private static OutgoingMessage MapSingle(DiscountEvaluation evaluation)
	{
		return DiscountIntegrationEvents.ToOutgoingMessage(
			Assert.Single(evaluation.DomainEvents),
			evaluation,
			Now)!;
	}

	private static TEvent Read<TEvent>(OutgoingMessage message)
	{
		return MessageSerializer.Deserialize<TEvent>(Encoding.UTF8.GetBytes(message.Payload));
	}
}
