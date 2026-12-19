namespace BuildingBlocks.Contracts.Discount;

public sealed record DiscountAppliedV1(
	Guid OrderId,
	decimal Amount,
	string Currency,
	string? CouponCode,
	string Description) : IIntegrationEvent
{
	public static string EventName => "discount.discount-applied.v1";
}
