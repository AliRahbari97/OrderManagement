namespace BuildingBlocks.Application.Persistence;

/// <summary>
/// Serializes use cases that work on the same thing, for example two messages about one order handled
/// at the same time. <see cref="AcquireAsync"/> waits until no other transaction holds the lock for the key,
/// then holds it until the current transaction commits or rolls back.
/// </summary>
public interface ITransactionLock
{
	Task AcquireAsync(
		Guid key,
		CancellationToken cancellationToken = default);
}
