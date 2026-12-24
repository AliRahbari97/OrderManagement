using BuildingBlocks.Messaging;
using Microsoft.EntityFrameworkCore;

namespace BuildingBlocks.Inbox;

internal sealed class EfCoreInbox<TDbContext> : IInbox
	where TDbContext : DbContext
{
	private readonly TDbContext _dbContext;

	public EfCoreInbox(TDbContext dbContext)
	{
		_dbContext = dbContext;
	}

	public Task<bool> HasProcessedAsync(
		IncomingMessageContext message,
		CancellationToken cancellationToken = default)
	{
		return _dbContext.Set<InboxMessage>().AnyAsync(
			inbox => inbox.MessageId == message.MessageId && inbox.Consumer == message.QueueName,
			cancellationToken);
	}
}
