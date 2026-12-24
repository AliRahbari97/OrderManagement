using BuildingBlocks.Application.Commands;
using BuildingBlocks.Contracts.Ordering;
using BuildingBlocks.Messaging;
using Discount.Application.Cancellations.Commands;

namespace Discount.Application.Cancellations.IntegrationEvents;

public sealed class OrderCancelledHandler : IIntegrationEventHandler<OrderCancelledV1>
{
	private readonly ICommandHandler<RecordOrderCancellationCommand> _commandHandler;

	public OrderCancelledHandler(
		ICommandHandler<RecordOrderCancellationCommand> commandHandler)
	{
		_commandHandler = commandHandler;
	}

	public Task HandleAsync(
		OrderCancelledV1 integrationEvent,
		IncomingMessageContext context,
		CancellationToken cancellationToken = default)
	{
		// A cancellation is compensated whether or not the order was confirmed: a coupon can be
		// redeemed for a placed order whose discount result Ordering then ignored.
		return _commandHandler.Handle(
			new RecordOrderCancellationCommand(
				integrationEvent.OrderId,
				integrationEvent.CustomerId),
			cancellationToken);
	}
}
