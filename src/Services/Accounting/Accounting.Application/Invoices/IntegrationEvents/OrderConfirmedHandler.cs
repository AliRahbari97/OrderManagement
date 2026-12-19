using Accounting.Application.Invoices.Commands;
using BuildingBlocks.Application.Commands;
using BuildingBlocks.Contracts.Ordering;
using BuildingBlocks.Messaging;

namespace Accounting.Application.Invoices.IntegrationEvents;

public sealed class OrderConfirmedHandler : IIntegrationEventHandler<OrderConfirmedV1>
{
	private readonly ICommandHandler<IssueInvoiceCommand> _commandHandler;

	public OrderConfirmedHandler(
		ICommandHandler<IssueInvoiceCommand> commandHandler)
	{
		_commandHandler = commandHandler;
	}

	public Task HandleAsync(
		OrderConfirmedV1 integrationEvent,
		IncomingMessageContext context,
		CancellationToken cancellationToken = default)
	{
		return _commandHandler.Handle(
			new IssueInvoiceCommand(
				integrationEvent.OrderId,
				integrationEvent.CustomerId,
				integrationEvent.Currency,
				integrationEvent.Lines
					.Select(line => new IssueInvoiceLine(
						line.ProductId,
						line.UnitPrice,
						line.Quantity))
					.ToList(),
				integrationEvent.Discount,
				integrationEvent.Total),
			cancellationToken);
	}
}
