using Accounting.Application.CreditNotes.Commands;
using BuildingBlocks.Application.Commands;
using BuildingBlocks.Contracts.Ordering;
using BuildingBlocks.Messaging;

namespace Accounting.Application.CreditNotes.IntegrationEvents;

public sealed class OrderCancelledHandler : IIntegrationEventHandler<OrderCancelledV1>
{
	private readonly ICommandHandler<CancelOrderInvoiceCommand> _commandHandler;

	public OrderCancelledHandler(
		ICommandHandler<CancelOrderInvoiceCommand> commandHandler)
	{
		_commandHandler = commandHandler;
	}

	public Task HandleAsync(
		OrderCancelledV1 integrationEvent,
		IncomingMessageContext context,
		CancellationToken cancellationToken = default)
	{
		// Recorded even when the order was never confirmed: it costs one row and keeps the rule simple.
		return _commandHandler.Handle(
			new CancelOrderInvoiceCommand(
				integrationEvent.OrderId,
				integrationEvent.CustomerId),
			cancellationToken);
	}
}
