using BuildingBlocks.Messaging;
using BuildingBlocks.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BuildingBlocks.Inbox;

/// <summary>
/// Records the message being handled in the same transaction as the changes it caused. If the handler fails,
/// both roll back and the message is processed again; if it succeeds, a redelivery finds the record.
/// </summary>
public sealed class InboxRecorder<TDbContext> : IBeforeCommitHook<TDbContext>
	where TDbContext : DbContext
{
	private readonly TDbContext _dbContext;
	private readonly IncomingMessageAccessor _messageAccessor;
	private readonly TimeProvider _timeProvider;
	private bool _recorded;

	public InboxRecorder(
		TDbContext dbContext,
		IncomingMessageAccessor messageAccessor,
		TimeProvider timeProvider)
	{
		_dbContext = dbContext;
		_messageAccessor = messageAccessor;
		_timeProvider = timeProvider;
	}

	public void BeforeCommit()
	{
		var message = _messageAccessor.Current;

		// HTTP requests have no message, and a message is recorded once even if its handler commits twice.
		if (message is null || string.IsNullOrEmpty(message.MessageId) || _recorded)
			return;

		_dbContext.Set<InboxMessage>().Add(InboxMessage.From(
			message,
			_timeProvider.GetUtcNow().UtcDateTime));

		_recorded = true;
	}
}
