namespace BuildingBlocks.Contracts.Discount;

public sealed record CouponRejectedV1(
	Guid OrderId,
	string CouponCode,
	string Reason) : IIntegrationEvent
{
	public static string EventName => "discount.coupon-rejected.v1";
}
