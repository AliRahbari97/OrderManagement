namespace BuildingBlocks.Contracts.Ordering;

public sealed record OrderPlacedV1(
	Guid OrderId,
	Guid CustomerId,
	string Currency,
	decimal Subtotal,
	string? CouponCode,
	IReadOnlyList<OrderLineV1> Lines) : IIntegrationEvent
{
	public static string EventName => "ordering.order-placed.v1";
}
