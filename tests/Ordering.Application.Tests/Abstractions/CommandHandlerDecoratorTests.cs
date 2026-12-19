using Microsoft.Extensions.Logging.Abstractions;
using Ordering.Application.Abstractions;
using Ordering.Application.Abstractions.Decorators;
using Ordering.Application.Tests.Fakes;

namespace Ordering.Application.Tests.Abstractions;

public class CommandHandlerDecoratorTests
{
	private readonly FakeUnitOfWork _unitOfWork = new();

	[Fact]
	public async Task UnitOfWork_ShouldSaveChanges_AfterHandlerSucceeds()
	{
		var inner = new RecordingHandler();
		var decorator = new UnitOfWorkCommandHandlerDecorator<TestCommand>(
			inner,
			_unitOfWork);

		await decorator.Handle(new TestCommand());

		Assert.True(inner.WasCalled);
		Assert.Equal(1, _unitOfWork.SaveCount);
	}

	[Fact]
	public async Task UnitOfWork_ShouldNotSaveChanges_WhenHandlerThrows()
	{
		var decorator = new UnitOfWorkCommandHandlerDecorator<TestCommand>(
			new FailingHandler(),
			_unitOfWork);

		await Assert.ThrowsAsync<InvalidOperationException>(
			() => decorator.Handle(new TestCommand()));

		Assert.Equal(0, _unitOfWork.SaveCount);
	}

	[Fact]
	public async Task UnitOfWork_ShouldReturnHandlerResult()
	{
		var decorator = new UnitOfWorkCommandHandlerDecorator<TestCommand, int>(
			new ResultHandler(),
			_unitOfWork);

		var result = await decorator.Handle(new TestCommand());

		Assert.Equal(42, result);
		Assert.Equal(1, _unitOfWork.SaveCount);
	}

	[Fact]
	public async Task Logging_ShouldCallInnerHandler()
	{
		var inner = new RecordingHandler();
		var decorator = new LoggingCommandHandlerDecorator<TestCommand>(
			inner,
			NullLogger<LoggingCommandHandlerDecorator<TestCommand>>.Instance);

		await decorator.Handle(new TestCommand());

		Assert.True(inner.WasCalled);
	}

	[Fact]
	public async Task Logging_ShouldRethrowHandlerException()
	{
		var decorator = new LoggingCommandHandlerDecorator<TestCommand>(
			new FailingHandler(),
			NullLogger<LoggingCommandHandlerDecorator<TestCommand>>.Instance);

		await Assert.ThrowsAsync<InvalidOperationException>(
			() => decorator.Handle(new TestCommand()));
	}

	public sealed record TestCommand;

	private sealed class RecordingHandler : ICommandHandler<TestCommand>
	{
		public bool WasCalled { get; private set; }

		public Task Handle(
			TestCommand command,
			CancellationToken cancellationToken = default)
		{
			WasCalled = true;

			return Task.CompletedTask;
		}
	}

	private sealed class FailingHandler : ICommandHandler<TestCommand>
	{
		public Task Handle(
			TestCommand command,
			CancellationToken cancellationToken = default)
		{
			throw new InvalidOperationException("Handler failed.");
		}
	}

	private sealed class ResultHandler : ICommandHandler<TestCommand, int>
	{
		public Task<int> Handle(
			TestCommand command,
			CancellationToken cancellationToken = default)
		{
			return Task.FromResult(42);
		}
	}
}
