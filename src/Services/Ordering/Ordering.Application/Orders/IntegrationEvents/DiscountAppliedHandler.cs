using BuildingBlocks.Application.Commands;
using BuildingBlocks.Contracts.Discount;
using BuildingBlocks.Messaging;
using Ordering.Application.Orders.Commands;

namespace Ordering.Application.Orders.IntegrationEvents;

public sealed class DiscountAppliedHandler : IIntegrationEventHandler<DiscountAppliedV1>
{
	private readonly ICommandHandler<ApplyOrderDiscountCommand> _commandHandler;

	public DiscountAppliedHandler(
		ICommandHandler<ApplyOrderDiscountCommand> commandHandler)
	{
		_commandHandler = commandHandler;
	}

	public Task HandleAsync(
		DiscountAppliedV1 integrationEvent,
		IncomingMessageContext context,
		CancellationToken cancellationToken = default)
	{
		return _commandHandler.Handle(
			new ApplyOrderDiscountCommand(
				integrationEvent.OrderId,
				integrationEvent.Amount,
				integrationEvent.Currency,
				integrationEvent.CouponCode,
				integrationEvent.Description),
			cancellationToken);
	}
}
