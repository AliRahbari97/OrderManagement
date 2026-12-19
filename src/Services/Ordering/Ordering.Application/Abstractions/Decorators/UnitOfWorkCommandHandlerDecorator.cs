using Ordering.Application.Interfaces;

namespace Ordering.Application.Abstractions.Decorators;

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

	public async Task Handle(
		TCommand command,
		CancellationToken cancellationToken = default)
	{
		await _inner.Handle(
			command,
			cancellationToken);

		await _unitOfWork.SaveChangesAsync(cancellationToken);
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

	public async Task<TResult> Handle(
		TCommand command,
		CancellationToken cancellationToken = default)
	{
		var result = await _inner.Handle(
			command,
			cancellationToken);

		await _unitOfWork.SaveChangesAsync(cancellationToken);

		return result;
	}
}
