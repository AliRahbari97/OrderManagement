using Ordering.Application.Interfaces;

namespace Ordering.Application.Tests.Fakes;

public class FakeUnitOfWork : IUnitOfWork
{
	public int SaveCount { get; private set; }

	public Task SaveChangesAsync(CancellationToken cancellationToken = default)
	{
		SaveCount++;

		return Task.CompletedTask;
	}
}
