namespace BuildingBlocks.Messaging;

/// <summary>Remembers which messages a consumer has already processed, so a duplicate is skipped.</summary>
public interface IInbox
{
	Task<bool> HasProcessedAsync(
		IncomingMessageContext message,
		CancellationToken cancellationToken = default);
}
