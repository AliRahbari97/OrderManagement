using BuildingBlocks.Domain;
using Microsoft.EntityFrameworkCore;

namespace BuildingBlocks.Outbox;

public sealed class DomainEventOutboxWriter<TDbContext>
	where TDbContext : DbContext
{
	private readonly TDbContext _dbContext;
	private readonly IDomainEventMapper _mapper;
	private readonly TimeProvider _timeProvider;

	public DomainEventOutboxWriter(
		TDbContext dbContext,
		IDomainEventMapper mapper,
		TimeProvider timeProvider)
	{
		_dbContext = dbContext;
		_mapper = mapper;
		_timeProvider = timeProvider;
	}

	public void WritePendingDomainEvents()
	{
		var sources = _dbContext.ChangeTracker.Entries<IHasDomainEvents>()
			.Select(entry => entry.Entity)
			.Where(source => source.DomainEvents.Count > 0)
			.ToList();

		var occurredOnUtc = _timeProvider.GetUtcNow().UtcDateTime;
		var outboxMessages = _dbContext.Set<OutboxMessage>();

		foreach (var source in sources)
		{
			foreach (var domainEvent in source.DomainEvents)
			{
				var message = _mapper.Map(
					domainEvent,
					source,
					occurredOnUtc);

				if (message is not null)
					outboxMessages.Add(OutboxMessage.From(message));
			}

			source.ClearDomainEvents();
		}
	}
}
