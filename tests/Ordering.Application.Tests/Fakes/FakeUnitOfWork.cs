using BuildingBlocks.Application.Persistence;

namespace Ordering.Application.Tests.Fakes;

public class FakeUnitOfWork : IUnitOfWork
{
	public Task BeginAsync(CancellationToken cancellationToken = default)
	{
		return Task.CompletedTask;
	}

	public Task CommitAsync(CancellationToken cancellationToken = default)
	{
		return Task.CompletedTask;
	}

	public Task RollbackAsync(CancellationToken cancellationToken = default)
	{
		return Task.CompletedTask;
	}
}
