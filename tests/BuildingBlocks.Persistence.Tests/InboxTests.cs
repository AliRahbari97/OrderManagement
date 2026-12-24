using BuildingBlocks.Inbox;
using BuildingBlocks.Messaging;
using Microsoft.EntityFrameworkCore;

namespace BuildingBlocks.Persistence.Tests;

public sealed class InboxTests : IDisposable
{
	private readonly TestDatabase _database = new();

	[Fact]
	public async Task HandledMessage_ShouldBeRecordedWithTheHandlersChanges()
	{
		var message = Message("message-1", "accounting.order-confirmed");

		await HandleAsync(message, context => context.Widgets.Add(Widget.Create("from handler")));

		await using var verify = _database.CreateContext();
		var recorded = await verify.Set<InboxMessage>().SingleAsync();

		Assert.Equal("message-1", recorded.MessageId);
		Assert.Equal("accounting.order-confirmed", recorded.Consumer);
		Assert.Equal(1, await verify.Widgets.CountAsync());
		Assert.True(await new EfCoreInbox<TestDbContext>(verify).HasProcessedAsync(message));
	}

	[Fact]
	public async Task FailedHandler_ShouldLeaveNoRecord()
	{
		var message = Message("message-1", "discount.order-placed");

		await using (var context = _database.CreateContext())
		{
			var unitOfWork = UnitOfWorkFor(context, message);

			await unitOfWork.BeginAsync();
			context.Widgets.Add(Widget.Create("half done"));
			await unitOfWork.RollbackAsync();
		}

		await using var verify = _database.CreateContext();
		Assert.False(await new EfCoreInbox<TestDbContext>(verify).HasProcessedAsync(message));
		Assert.Equal(0, await verify.Widgets.CountAsync());
	}

	[Fact]
	public async Task SameMessage_ShouldBeProcessedOncePerConsumer()
	{
		await HandleAsync(Message("message-1", "discount.order-cancelled"), _ => { });

		await using var verify = _database.CreateContext();
		var inbox = new EfCoreInbox<TestDbContext>(verify);

		Assert.True(await inbox.HasProcessedAsync(Message("message-1", "discount.order-cancelled")));
		Assert.False(await inbox.HasProcessedAsync(Message("message-1", "accounting.order-cancelled")));
		Assert.False(await inbox.HasProcessedAsync(Message("message-2", "discount.order-cancelled")));
	}

	[Fact]
	public async Task DuplicateRecord_ShouldFailTheCommit()
	{
		// Two instances handling the same message at once: the second commit hits the key and rolls back.
		var message = Message("message-1", "ordering.discount-applied");
		await HandleAsync(message, _ => { });

		await Assert.ThrowsAsync<DbUpdateException>(() => HandleAsync(message, _ => { }));
	}

	[Fact]
	public async Task WithoutAMessage_ShouldRecordNothing()
	{
		// An HTTP request runs the same unit of work, but there is no message to remember.
		await using (var context = _database.CreateContext())
		{
			var unitOfWork = UnitOfWorkFor(context, message: null);

			await unitOfWork.BeginAsync();
			context.Widgets.Add(Widget.Create("from http"));
			await unitOfWork.CommitAsync();
		}

		await using var verify = _database.CreateContext();
		Assert.Equal(0, await verify.Set<InboxMessage>().CountAsync());
	}

	public void Dispose()
	{
		_database.Dispose();
	}

	private async Task HandleAsync(
		IncomingMessageContext message,
		Action<TestDbContext> handle)
	{
		await using var context = _database.CreateContext();
		var unitOfWork = UnitOfWorkFor(context, message);

		await unitOfWork.BeginAsync();
		handle(context);
		await unitOfWork.CommitAsync();
	}

	private static EfCoreUnitOfWork<TestDbContext> UnitOfWorkFor(
		TestDbContext context,
		IncomingMessageContext? message)
	{
		var recorder = new InboxRecorder<TestDbContext>(
			context,
			new IncomingMessageAccessor { Current = message },
			TimeProvider.System);

		return new EfCoreUnitOfWork<TestDbContext>(context, [recorder]);
	}

	private static IncomingMessageContext Message(string messageId, string queueName)
	{
		return new IncomingMessageContext(messageId, "test.event.v1", null, false, queueName);
	}
}
