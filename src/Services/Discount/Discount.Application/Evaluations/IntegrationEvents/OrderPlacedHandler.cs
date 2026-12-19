using BuildingBlocks.Application.Commands;
using BuildingBlocks.Contracts.Ordering;
using BuildingBlocks.Messaging;
using Discount.Application.Evaluations.Commands;

namespace Discount.Application.Evaluations.IntegrationEvents;

public sealed class OrderPlacedHandler : IIntegrationEventHandler<OrderPlacedV1>
{
	private readonly ICommandHandler<EvaluateOrderDiscountCommand> _commandHandler;

	public OrderPlacedHandler(
		ICommandHandler<EvaluateOrderDiscountCommand> commandHandler)
	{
		_commandHandler = commandHandler;
	}

	public Task HandleAsync(
		OrderPlacedV1 integrationEvent,
		IncomingMessageContext context,
		CancellationToken cancellationToken = default)
	{
		return _commandHandler.Handle(
			new EvaluateOrderDiscountCommand(
				integrationEvent.OrderId,
				integrationEvent.CustomerId,
				integrationEvent.Subtotal,
				integrationEvent.Currency,
				integrationEvent.CouponCode),
			cancellationToken);
	}
}
