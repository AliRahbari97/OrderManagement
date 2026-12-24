using BuildingBlocks.Application.Exceptions;
using BuildingBlocks.Application.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace BuildingBlocks.Persistence;

/// <summary>
/// Wraps a whole use case in one database transaction. Changes are saved and committed together,
/// and anything the handler wrote to the database directly (for example a number taken from a counter)
/// is rolled back with them on failure.
/// </summary>
public sealed class EfCoreUnitOfWork<TDbContext> : IUnitOfWork
	where TDbContext : DbContext
{
	private readonly TDbContext _dbContext;
	private readonly IReadOnlyList<IBeforeCommitHook<TDbContext>> _hooks;
	private IDbContextTransaction? _transaction;

	public EfCoreUnitOfWork(
		TDbContext dbContext,
		IEnumerable<IBeforeCommitHook<TDbContext>> hooks)
	{
		_dbContext = dbContext;
		_hooks = hooks.ToList();
	}

	public async Task BeginAsync(CancellationToken cancellationToken = default)
	{
		if (_transaction is not null)
			throw new InvalidOperationException("A transaction is already in progress.");

		_transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
	}

	public async Task CommitAsync(CancellationToken cancellationToken = default)
	{
		var transaction = _transaction
			?? throw new InvalidOperationException("No transaction is in progress.");

		foreach (var hook in _hooks)
			hook.BeforeCommit();

		try
		{
			await _dbContext.SaveChangesAsync(cancellationToken);
		}
		catch (DbUpdateConcurrencyException exception)
		{
			throw new ConcurrencyConflictException(exception);
		}

		await transaction.CommitAsync(cancellationToken);
		await EndTransactionAsync();
	}

	public async Task RollbackAsync(CancellationToken cancellationToken = default)
	{
		if (_transaction is null)
			return;

		await _transaction.RollbackAsync(cancellationToken);
		await EndTransactionAsync();
	}

	private async Task EndTransactionAsync()
	{
		if (_transaction is null)
			return;

		await _transaction.DisposeAsync();
		_transaction = null;
	}
}
