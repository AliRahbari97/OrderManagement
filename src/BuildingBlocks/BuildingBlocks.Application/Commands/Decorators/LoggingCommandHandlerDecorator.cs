using System.Diagnostics;
using Microsoft.Extensions.Logging;

namespace BuildingBlocks.Application.Commands.Decorators;

public sealed class LoggingCommandHandlerDecorator<TCommand> : ICommandHandler<TCommand>
{
	private readonly ICommandHandler<TCommand> _inner;
	private readonly ILogger<LoggingCommandHandlerDecorator<TCommand>> _logger;

	public LoggingCommandHandlerDecorator(
		ICommandHandler<TCommand> inner,
		ILogger<LoggingCommandHandlerDecorator<TCommand>> logger)
	{
		_inner = inner;
		_logger = logger;
	}

	public Task Handle(
		TCommand command,
		CancellationToken cancellationToken = default)
	{
		return CommandLogging.Run(
			_logger,
			typeof(TCommand).Name,
			async () =>
			{
				await _inner.Handle(
					command,
					cancellationToken);

				return true;
			});
	}
}

public sealed class LoggingCommandHandlerDecorator<TCommand, TResult> : ICommandHandler<TCommand, TResult>
{
	private readonly ICommandHandler<TCommand, TResult> _inner;
	private readonly ILogger<LoggingCommandHandlerDecorator<TCommand, TResult>> _logger;

	public LoggingCommandHandlerDecorator(
		ICommandHandler<TCommand, TResult> inner,
		ILogger<LoggingCommandHandlerDecorator<TCommand, TResult>> logger)
	{
		_inner = inner;
		_logger = logger;
	}

	public Task<TResult> Handle(
		TCommand command,
		CancellationToken cancellationToken = default)
	{
		return CommandLogging.Run(
			_logger,
			typeof(TCommand).Name,
			() => _inner.Handle(
				command,
				cancellationToken));
	}
}

internal static class CommandLogging
{
	public static async Task<TResult> Run<TResult>(
		ILogger logger,
		string commandName,
		Func<Task<TResult>> handle)
	{
		logger.LogInformation(
			"Handling {CommandName}",
			commandName);

		var stopwatch = Stopwatch.StartNew();

		try
		{
			var result = await handle();

			logger.LogInformation(
				"Handled {CommandName} in {ElapsedMilliseconds} ms",
				commandName,
				stopwatch.ElapsedMilliseconds);

			return result;
		}
		catch (Exception exception)
		{
			logger.LogWarning(
				exception,
				"Failed {CommandName} after {ElapsedMilliseconds} ms",
				commandName,
				stopwatch.ElapsedMilliseconds);

			throw;
		}
	}
}
