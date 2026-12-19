namespace BuildingBlocks.Contracts.Ordering;

public sealed record OrderCancelledV1(
	Guid OrderId,
	Guid CustomerId,
	bool WasConfirmed) : IIntegrationEvent
{
	public static string EventName => "ordering.order-cancelled.v1";
}
