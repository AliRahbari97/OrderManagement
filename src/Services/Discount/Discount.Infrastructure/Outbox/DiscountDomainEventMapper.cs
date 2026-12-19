using BuildingBlocks.Domain;
using BuildingBlocks.Messaging;
using BuildingBlocks.Outbox;
using Discount.Application.Evaluations.IntegrationEvents;
using Discount.Domain.Entities.Evaluations;

namespace Discount.Infrastructure.Outbox;

internal sealed class DiscountDomainEventMapper : IDomainEventMapper
{
	public OutgoingMessage? Map(
		IDomainEvent domainEvent,
		IHasDomainEvents source,
		DateTime occurredOnUtc)
	{
		return source is DiscountEvaluation evaluation
			? DiscountIntegrationEvents.ToOutgoingMessage(
				domainEvent,
				evaluation,
				occurredOnUtc)
			: null;
	}
}
