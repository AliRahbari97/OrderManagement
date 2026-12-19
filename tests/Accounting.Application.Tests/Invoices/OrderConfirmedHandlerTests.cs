using Accounting.Application.Invoices.Commands;
using Accounting.Application.Invoices.IntegrationEvents;
using BuildingBlocks.Application.Commands;
using BuildingBlocks.Contracts.Ordering;
using BuildingBlocks.Messaging;

namespace Accounting.Application.Tests.Invoices;

public class OrderConfirmedHandlerTests
{
	[Fact]
	public async Task HandleAsync_ShouldSendIssueInvoiceCommandWithOrderData()
	{
		var commandHandler = new CapturingHandler();
		var handler = new OrderConfirmedHandler(commandHandler);
		var productId = Guid.NewGuid();
		var orderConfirmed = new OrderConfirmedV1(
			Guid.NewGuid(),
			Guid.NewGuid(),
			"EUR",
			200m,
			20m,
			180m,
			"SUMMER10",
			[new OrderLineV1(productId, 100m, 2)]);

		await handler.HandleAsync(
			orderConfirmed,
			new IncomingMessageContext("message-1", OrderConfirmedV1.EventName, null, false));

		var command = commandHandler.Received!;

		Assert.Equal(orderConfirmed.OrderId, command.OrderId);
		Assert.Equal(orderConfirmed.CustomerId, command.CustomerId);
		Assert.Equal("EUR", command.Currency);
		Assert.Equal(20m, command.Discount);
		Assert.Equal(180m, command.ExpectedTotal);
		Assert.Equal(new IssueInvoiceLine(productId, 100m, 2), Assert.Single(command.Lines));
	}

	private sealed class CapturingHandler : ICommandHandler<IssueInvoiceCommand>
	{
		public IssueInvoiceCommand? Received { get; private set; }

		public Task Handle(
			IssueInvoiceCommand command,
			CancellationToken cancellationToken = default)
		{
			Received = command;

			return Task.CompletedTask;
		}
	}
}
