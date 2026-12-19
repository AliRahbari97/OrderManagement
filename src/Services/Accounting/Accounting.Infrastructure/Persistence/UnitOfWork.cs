using BuildingBlocks.Application.Exceptions;
using BuildingBlocks.Application.Persistence;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.EntityFrameworkCore;

namespace Accounting.Infrastructure.Persistence;

internal sealed class UnitOfWork : IUnitOfWork
{
	private readonly AccountingDbContext _dbContext;
	private IDbContextTransaction? _transaction;

	public UnitOfWork(AccountingDbContext dbContext)
	{
		_dbContext = dbContext;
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
