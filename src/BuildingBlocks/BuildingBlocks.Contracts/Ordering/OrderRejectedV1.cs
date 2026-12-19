namespace BuildingBlocks.Contracts.Ordering;

public sealed record OrderRejectedV1(
	Guid OrderId,
	Guid CustomerId,
	string Reason) : IIntegrationEvent
{
	public static string EventName => "ordering.order-rejected.v1";
}
