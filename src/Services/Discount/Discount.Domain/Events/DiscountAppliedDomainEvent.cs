using BuildingBlocks.Domain;

namespace Discount.Domain.Events;

public sealed record DiscountAppliedDomainEvent(
	Guid EvaluationId,
	Guid OrderId) : IDomainEvent;
