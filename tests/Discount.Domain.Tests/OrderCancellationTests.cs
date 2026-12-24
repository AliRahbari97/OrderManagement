using Discount.Domain.Entities.Cancellations;
using static Discount.Domain.Tests.DiscountTestData;

namespace Discount.Domain.Tests;

public class OrderCancellationTests
{
	[Fact]
	public void Record_ShouldRememberTheReleasedRedemption()
	{
		var orderId = Guid.NewGuid();
		var redemption = CreateCoupon().Redeem(orderId, Guid.NewGuid(), Euros(100m), 0, Now);

		var cancellation = OrderCancellation.Record(orderId, redemption.CustomerId, redemption, Now);

		Assert.Equal(orderId, cancellation.OrderId);
		Assert.Equal(redemption.Id, cancellation.ReleasedRedemptionId);
		Assert.Equal(Now, cancellation.CancelledOnUtc);
	}

	[Fact]
	public void Record_WithoutRedemption_ShouldBeAllowed()
	{
		Assert.Null(OrderCancellation.Record(Guid.NewGuid(), Guid.NewGuid(), null, Now).ReleasedRedemptionId);
	}

	[Fact]
	public void Record_WithRedemptionOfAnotherOrder_ShouldThrow()
	{
		var redemption = CreateCoupon().Redeem(Guid.NewGuid(), Guid.NewGuid(), Euros(100m), 0, Now);

		Assert.Throws<ArgumentException>(
			() => OrderCancellation.Record(Guid.NewGuid(), Guid.NewGuid(), redemption, Now));
	}
}
