namespace BuildingBlocks.Contracts.Ordering;

public sealed record OrderConfirmedV1(
	Guid OrderId,
	Guid CustomerId,
	string Currency,
	decimal Subtotal,
	decimal Discount,
	decimal Total,
	string? CouponCode,
	IReadOnlyList<OrderLineV1> Lines) : IIntegrationEvent
{
	public static string EventName => "ordering.order-confirmed.v1";
}
