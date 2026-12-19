namespace Ordering.Application.Orders.Commands;

public sealed record RejectOrderCouponCommand(
	Guid OrderId,
	string Reason);
