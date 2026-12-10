using Microsoft.EntityFrameworkCore;
using Ordering.Application.Exceptions;
using Ordering.Application.Interfaces;

namespace Ordering.Infrastructure.Persistence;

internal sealed class UnitOfWork : IUnitOfWork
{
	private readonly OrderingDbContext _dbContext;

	public UnitOfWork(OrderingDbContext dbContext)
	{
		_dbContext = dbContext;
	}

	public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
	{
		try
		{
			await _dbContext.SaveChangesAsync(cancellationToken);
		}
		catch (DbUpdateConcurrencyException exception)
		{
			throw new ConcurrencyConflictException(exception);
		}
	}
}
