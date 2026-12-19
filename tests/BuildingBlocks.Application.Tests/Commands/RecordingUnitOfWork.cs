using BuildingBlocks.Application.Persistence;

namespace BuildingBlocks.Application.Tests.Commands;

internal sealed class RecordingUnitOfWork : IUnitOfWork
{
	public List<string> Calls { get; } = new();

	public Task BeginAsync(CancellationToken cancellationToken = default)
	{
		Calls.Add("Begin");

		return Task.CompletedTask;
	}

	public Task CommitAsync(CancellationToken cancellationToken = default)
	{
		Calls.Add("Commit");

		return Task.CompletedTask;
	}

	public Task RollbackAsync(CancellationToken cancellationToken = default)
	{
		Calls.Add("Rollback");

		return Task.CompletedTask;
	}
}
