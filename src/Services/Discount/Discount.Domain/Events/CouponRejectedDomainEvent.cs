using BuildingBlocks.Domain;

namespace Discount.Domain.Events;

public sealed record CouponRejectedDomainEvent(
	Guid EvaluationId,
	Guid OrderId,
	string Reason) : IDomainEvent;
