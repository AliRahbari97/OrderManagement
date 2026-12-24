using BuildingBlocks.Application.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BuildingBlocks.Persistence;

/// <summary>
/// <see cref="ITransactionLock"/> on a PostgreSQL transaction-level advisory lock. It is released by the
/// database when the transaction ends, so it cannot leak, and it works across every instance of the service.
/// </summary>
public sealed class PostgresTransactionLock<TDbContext> : ITransactionLock
	where TDbContext : DbContext
{
	private readonly TDbContext _dbContext;

	public PostgresTransactionLock(TDbContext dbContext)
	{
		_dbContext = dbContext;
	}

	public async Task AcquireAsync(
		Guid key,
		CancellationToken cancellationToken = default)
	{
		if (_dbContext.Database.CurrentTransaction is null)
			throw new InvalidOperationException(
				"A transaction lock can only be taken inside a transaction.");

		var lockKey = KeyFor(key);

		await _dbContext.Database.ExecuteSqlAsync(
			$"SELECT pg_advisory_xact_lock({lockKey})",
			cancellationToken);
	}

	/// <summary>
	/// Folds the 128-bit id into the 64-bit key PostgreSQL expects. Two ids sharing a key only means they
	/// wait for each other, which is safe.
	/// </summary>
	public static long KeyFor(Guid key)
	{
		Span<byte> bytes = stackalloc byte[16];
		key.TryWriteBytes(bytes);

		return BitConverter.ToInt64(bytes[..8]) ^ BitConverter.ToInt64(bytes[8..]);
	}
}
