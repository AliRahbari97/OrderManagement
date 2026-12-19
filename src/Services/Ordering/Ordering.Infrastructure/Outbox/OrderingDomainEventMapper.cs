using BuildingBlocks.Domain;
using BuildingBlocks.Messaging;
using BuildingBlocks.Outbox;
using Ordering.Application.Orders.IntegrationEvents;
using Ordering.Domain.Entities.Orders;

namespace Ordering.Infrastructure.Outbox;

internal sealed class OrderingDomainEventMapper : IDomainEventMapper
{
	public OutgoingMessage? Map(
		IDomainEvent domainEvent,
		IHasDomainEvents source,
		DateTime occurredOnUtc)
	{
		return source is Order order
			? OrderIntegrationEvents.ToOutgoingMessage(
				domainEvent,
				order,
				occurredOnUtc)
			: null;
	}
}
