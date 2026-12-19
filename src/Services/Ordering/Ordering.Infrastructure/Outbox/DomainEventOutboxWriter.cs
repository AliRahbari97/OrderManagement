using Ordering.Application.Orders.IntegrationEvents;
using Ordering.Domain.Entities.Orders;
using Ordering.Infrastructure.Persistence;

namespace Ordering.Infrastructure.Outbox;

internal sealed class DomainEventOutboxWriter
{
	private readonly OrderingDbContext _dbContext;
	private readonly TimeProvider _timeProvider;

	public DomainEventOutboxWriter(
		OrderingDbContext dbContext,
		TimeProvider timeProvider)
	{
		_dbContext = dbContext;
		_timeProvider = timeProvider;
	}

	public void WritePendingDomainEvents()
	{
		var orders = _dbContext.ChangeTracker.Entries<Order>()
			.Select(entry => entry.Entity)
			.Where(order => order.DomainEvents.Count > 0)
			.ToList();

		var occurredOnUtc = _timeProvider.GetUtcNow().UtcDateTime;

		foreach (var order in orders)
		{
			foreach (var domainEvent in order.DomainEvents)
			{
				var message = OrderIntegrationEvents.ToOutgoingMessage(
					domainEvent,
					order,
					occurredOnUtc);

				if (message is not null)
					_dbContext.OutboxMessages.Add(OutboxMessage.From(message));
			}

			order.ClearDomainEvents();
		}
	}
}
