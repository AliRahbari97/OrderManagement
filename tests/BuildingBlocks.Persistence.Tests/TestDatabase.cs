using BuildingBlocks.Domain;
using BuildingBlocks.Inbox;
using BuildingBlocks.Outbox;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace BuildingBlocks.Persistence.Tests;

/// <summary>An in-memory SQLite database that lives as long as the test, so real transactions are exercised.</summary>
public sealed class TestDatabase : IDisposable
{
	private readonly SqliteConnection _connection = new("DataSource=:memory:");

	public TestDatabase()
	{
		_connection.Open();

		using var context = CreateContext();
		context.Database.EnsureCreated();
	}

	public TestDbContext CreateContext()
	{
		var options = new DbContextOptionsBuilder<TestDbContext>()
			.UseSqlite(_connection)
			.UseSnakeCaseNamingConvention()
			.Options;

		return new TestDbContext(options);
	}

	public void Dispose()
	{
		_connection.Dispose();
	}
}

public sealed class TestDbContext : DbContext
{
	public TestDbContext(DbContextOptions<TestDbContext> options)
		: base(options)
	{
	}

	public DbSet<Widget> Widgets => Set<Widget>();

	public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

	protected override void OnModelCreating(ModelBuilder modelBuilder)
	{
		modelBuilder.Entity<Widget>(widget =>
		{
			widget.HasKey(x => x.Id);
			widget.Property(x => x.Id).ValueGeneratedNever();
			widget.Property(x => x.Version).IsConcurrencyToken();
			widget.Ignore(x => x.DomainEvents);
		});

		modelBuilder.ApplyConfiguration(new OutboxMessageConfiguration());
		modelBuilder.ApplyConfiguration(new InboxMessageConfiguration());
	}
}

public sealed class Widget : AggregateRoot<Guid>
{
	private Widget()
	{
		Name = null!;
	}

	public string Name { get; private set; }

	public int Version { get; private set; }

	public static Widget Create(string name)
	{
		var widget = new Widget
		{
			Id = Guid.CreateVersion7(),
			Name = name,
			Version = 1
		};

		widget.RaiseDomainEvent(new WidgetCreated(widget.Id));

		return widget;
	}

	public void Rename(string name)
	{
		Name = name;
		Version++;
	}
}

public sealed record WidgetCreated(Guid WidgetId) : IDomainEvent;
