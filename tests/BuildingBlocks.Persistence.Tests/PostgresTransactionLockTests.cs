using Microsoft.EntityFrameworkCore;

namespace BuildingBlocks.Persistence.Tests;

public sealed class PostgresTransactionLockTests : IDisposable
{
	private readonly TestDatabase _database = new();

	[Fact]
	public void KeyFor_ShouldBeStableAndDifferForDifferentIds()
	{
		var id = Guid.Parse("01a28fd8-38fa-7a00-8cd8-4d70175d0442");

		Assert.Equal(PostgresTransactionLock<TestDbContext>.KeyFor(id), PostgresTransactionLock<TestDbContext>.KeyFor(id));
		Assert.NotEqual(
			PostgresTransactionLock<TestDbContext>.KeyFor(id),
			PostgresTransactionLock<TestDbContext>.KeyFor(Guid.CreateVersion7()));
	}

	[Fact]
	public async Task Acquire_OutsideATransaction_ShouldThrow()
	{
		await using var context = _database.CreateContext();

		await Assert.ThrowsAsync<InvalidOperationException>(
			() => new PostgresTransactionLock<TestDbContext>(context).AcquireAsync(Guid.NewGuid()));
	}

	public void Dispose()
	{
		_database.Dispose();
	}
}
