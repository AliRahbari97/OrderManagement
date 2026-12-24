namespace Discount.Application.Cancellations.Commands;

public sealed record RecordOrderCancellationCommand(
	Guid OrderId,
	Guid CustomerId);
