using Microsoft.EntityFrameworkCore;

namespace BuildingBlocks.Persistence;

/// <summary>
/// Runs inside the unit of work's transaction, just before the changes of <typeparamref name="TDbContext"/>
/// are saved. Anything a hook adds to the context is saved and committed with the use case.
/// </summary>
public interface IBeforeCommitHook<TDbContext>
	where TDbContext : DbContext
{
	void BeforeCommit();
}
