using BuildingBlocks.Contracts;
using BuildingBlocks.Domain;
using BuildingBlocks.Messaging;
using BuildingBlocks.Outbox;
using Microsoft.EntityFrameworkCore;

namespace BuildingBlocks.Persistence.Tests;

public sealed class DomainEventOutboxWriterTests : IDisposable
{
	private static readonly DateTime Now = new(2026, 12, 24, 10, 0, 0, DateTimeKind.Utc);

	private readonly TestDatabase _database = new();

	[Fact]
	public async Task Commit_ShouldStoreMappedEventsInTheOutboxAndClearThem()
	{
		var widget = Widget.Create("first");

		await using (var context = _database.CreateContext())
		{
			var unitOfWork = new EfCoreUnitOfWork<TestDbContext>(
				context,
				[new DomainEventOutboxWriter<TestDbContext>(context, new WidgetMapper(), new FixedTimeProvider(Now))]);

			await unitOfWork.BeginAsync();
			context.Widgets.Add(widget);
			await unitOfWork.CommitAsync();
		}

		Assert.Empty(widget.DomainEvents);

		await using var verify = _database.CreateContext();
		var message = await verify.OutboxMessages.SingleAsync();

		Assert.Equal(WidgetCreatedV1.EventName, message.EventName);
		Assert.Equal(widget.Id.ToString(), message.CorrelationId);
		Assert.Equal(Now, message.OccurredOnUtc);
		Assert.Null(message.ProcessedOnUtc);
		Assert.Contains(widget.Id.ToString(), message.Payload);
	}

	[Fact]
	public void TraceParent_ShouldSurviveTheOutbox()
	{
		var message = new OutgoingMessage(
			Guid.CreateVersion7(),
			"test.widget-created.v1",
			"{}",
			Now,
			"correlation",
			"00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-01");

		Assert.Equal(message, OutboxMessage.From(message).ToOutgoingMessage());
	}

	[Fact]
	public async Task EventsTheMapperIgnores_ShouldNotBeStored()
	{
		await using var context = _database.CreateContext();
		var writer = new DomainEventOutboxWriter<TestDbContext>(context, new IgnoreAllMapper(), TimeProvider.System);

		context.Widgets.Add(Widget.Create("quiet"));
		writer.BeforeCommit();
		await context.SaveChangesAsync();

		Assert.Equal(0, await context.OutboxMessages.CountAsync());
	}

	public void Dispose()
	{
		_database.Dispose();
	}

	private sealed record WidgetCreatedV1(Guid WidgetId) : IIntegrationEvent
	{
		public static string EventName => "test.widget-created.v1";
	}

	private sealed class WidgetMapper : IDomainEventMapper
	{
		public OutgoingMessage? Map(IDomainEvent domainEvent, IHasDomainEvents source, DateTime occurredOnUtc)
		{
			return domainEvent is WidgetCreated created
				? OutgoingMessage.Create(new WidgetCreatedV1(created.WidgetId), occurredOnUtc, created.WidgetId.ToString())
				: null;
		}
	}

	private sealed class IgnoreAllMapper : IDomainEventMapper
	{
		public OutgoingMessage? Map(IDomainEvent domainEvent, IHasDomainEvents source, DateTime occurredOnUtc) => null;
	}

	private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
	{
		public override DateTimeOffset GetUtcNow() => now;
	}
}
