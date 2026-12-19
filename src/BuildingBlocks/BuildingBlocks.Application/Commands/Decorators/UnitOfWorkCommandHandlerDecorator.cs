using BuildingBlocks.Application.Persistence;

namespace BuildingBlocks.Application.Commands.Decorators;

public sealed class UnitOfWorkCommandHandlerDecorator<TCommand> : ICommandHandler<TCommand>
{
	private readonly ICommandHandler<TCommand> _inner;
	private readonly IUnitOfWork _unitOfWork;

	public UnitOfWorkCommandHandlerDecorator(
		ICommandHandler<TCommand> inner,
		IUnitOfWork unitOfWork)
	{
		_inner = inner;
		_unitOfWork = unitOfWork;
	}

	public Task Handle(
		TCommand command,
		CancellationToken cancellationToken = default)
	{
		return UnitOfWorkScope.Run(
			_unitOfWork,
			async () =>
			{
				await _inner.Handle(
					command,
					cancellationToken);

				return true;
			},
			cancellationToken);
	}
}

public sealed class UnitOfWorkCommandHandlerDecorator<TCommand, TResult> : ICommandHandler<TCommand, TResult>
{
	private readonly ICommandHandler<TCommand, TResult> _inner;
	private readonly IUnitOfWork _unitOfWork;

	public UnitOfWorkCommandHandlerDecorator(
		ICommandHandler<TCommand, TResult> inner,
		IUnitOfWork unitOfWork)
	{
		_inner = inner;
		_unitOfWork = unitOfWork;
	}

	public Task<TResult> Handle(
		TCommand command,
		CancellationToken cancellationToken = default)
	{
		return UnitOfWorkScope.Run(
			_unitOfWork,
			() => _inner.Handle(
				command,
				cancellationToken),
			cancellationToken);
	}
}

internal static class UnitOfWorkScope
{
	public static async Task<TResult> Run<TResult>(
		IUnitOfWork unitOfWork,
		Func<Task<TResult>> handle,
		CancellationToken cancellationToken)
	{
		await unitOfWork.BeginAsync(cancellationToken);

		try
		{
			var result = await handle();

			await unitOfWork.CommitAsync(cancellationToken);

			return result;
		}
		catch
		{
			await unitOfWork.RollbackAsync(CancellationToken.None);

			throw;
		}
	}
}
