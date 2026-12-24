using BuildingBlocks.Application.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace BuildingBlocks.Persistence.Tests;

public sealed class EfCoreUnitOfWorkTests : IDisposable
{
	private readonly TestDatabase _database = new();

	[Fact]
	public async Task Commit_ShouldSaveTrackedChanges()
	{
		await using var context = _database.CreateContext();
		var unitOfWork = UnitOfWorkFor(context);

		await unitOfWork.BeginAsync();
		context.Widgets.Add(Widget.Create("first"));
		await unitOfWork.CommitAsync();

		Assert.Equal(1, await CountWidgetsAsync());
	}

	[Fact]
	public async Task Rollback_ShouldUndoWhatWasWrittenInsideTheTransaction()
	{
		// Accounting takes its invoice number with SQL inside the transaction; a rollback must undo it.
		await using var context = _database.CreateContext();
		var unitOfWork = UnitOfWorkFor(context);

		await unitOfWork.BeginAsync();
		await context.Database.ExecuteSqlRawAsync(
			"INSERT INTO widgets (id, name, version) VALUES ({0}, 'direct', 1)",
			Guid.NewGuid());
		await unitOfWork.RollbackAsync();

		Assert.Equal(0, await CountWidgetsAsync());
	}

	[Fact]
	public async Task Commit_ShouldRunHooksBeforeSavingSoTheirChangesAreCommitted()
	{
		await using var context = _database.CreateContext();
		var hook = new AddWidgetHook(context);
		var unitOfWork = UnitOfWorkFor(context, hook);

		await unitOfWork.BeginAsync();
		await unitOfWork.CommitAsync();

		Assert.Equal(1, hook.Calls);
		Assert.Equal(1, await CountWidgetsAsync());
	}

	[Fact]
	public async Task Commit_WhenRowWasChangedMeanwhile_ShouldThrowConcurrencyConflict()
	{
		var widget = Widget.Create("original");
		await SeedAsync(widget);

		await using var context = _database.CreateContext();
		var unitOfWork = UnitOfWorkFor(context);

		await unitOfWork.BeginAsync();
		var loaded = await context.Widgets.SingleAsync();

		// Another writer bumps the version after we loaded the row.
		await context.Database.ExecuteSqlRawAsync("UPDATE widgets SET version = version + 1");

		loaded.Rename("mine");

		await Assert.ThrowsAsync<ConcurrencyConflictException>(() => unitOfWork.CommitAsync());
	}

	[Fact]
	public async Task Begin_Twice_ShouldThrow()
	{
		await using var context = _database.CreateContext();
		var unitOfWork = UnitOfWorkFor(context);

		await unitOfWork.BeginAsync();

		await Assert.ThrowsAsync<InvalidOperationException>(() => unitOfWork.BeginAsync());
	}

	[Fact]
	public async Task Commit_WithoutBegin_ShouldThrow()
	{
		await using var context = _database.CreateContext();

		await Assert.ThrowsAsync<InvalidOperationException>(() => UnitOfWorkFor(context).CommitAsync());
	}

	[Fact]
	public async Task Rollback_WithoutBegin_ShouldDoNothing()
	{
		await using var context = _database.CreateContext();

		await UnitOfWorkFor(context).RollbackAsync();
	}

	[Fact]
	public async Task AfterCommit_ANewTransactionCanBegin()
	{
		await using var context = _database.CreateContext();
		var unitOfWork = UnitOfWorkFor(context);

		await unitOfWork.BeginAsync();
		await unitOfWork.CommitAsync();
		await unitOfWork.BeginAsync();
		context.Widgets.Add(Widget.Create("second"));
		await unitOfWork.CommitAsync();

		Assert.Equal(1, await CountWidgetsAsync());
	}

	public void Dispose()
	{
		_database.Dispose();
	}

	private static EfCoreUnitOfWork<TestDbContext> UnitOfWorkFor(
		TestDbContext context,
		params IBeforeCommitHook<TestDbContext>[] hooks)
	{
		return new EfCoreUnitOfWork<TestDbContext>(context, hooks);
	}

	private async Task SeedAsync(Widget widget)
	{
		await using var context = _database.CreateContext();
		context.Widgets.Add(widget);
		await context.SaveChangesAsync();
	}

	private async Task<int> CountWidgetsAsync()
	{
		await using var context = _database.CreateContext();

		return await context.Widgets.CountAsync();
	}

	private sealed class AddWidgetHook : IBeforeCommitHook<TestDbContext>
	{
		private readonly TestDbContext _context;

		public AddWidgetHook(TestDbContext context)
		{
			_context = context;
		}

		public int Calls { get; private set; }

		public void BeforeCommit()
		{
			Calls++;
			_context.Widgets.Add(Widget.Create("from hook"));
		}
	}
}
