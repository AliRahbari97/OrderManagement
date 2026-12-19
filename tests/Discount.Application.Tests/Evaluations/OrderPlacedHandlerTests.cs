using BuildingBlocks.Application.Commands;
using BuildingBlocks.Contracts.Ordering;
using BuildingBlocks.Messaging;
using Discount.Application.Evaluations.Commands;
using Discount.Application.Evaluations.IntegrationEvents;

namespace Discount.Application.Tests.Evaluations;

public class OrderPlacedHandlerTests
{
	[Fact]
	public async Task HandleAsync_ShouldSendEvaluateCommandWithOrderData()
	{
		var commandHandler = new CapturingHandler();
		var orderPlaced = new OrderPlacedV1(
			Guid.NewGuid(),
			Guid.NewGuid(),
			"EUR",
			200m,
			"SUMMER10",
			[new OrderLineV1(Guid.NewGuid(), 100m, 2)]);

		await new OrderPlacedHandler(commandHandler).HandleAsync(
			orderPlaced,
			new IncomingMessageContext("message-1", OrderPlacedV1.EventName, null, false));

		Assert.Equal(
			new EvaluateOrderDiscountCommand(
				orderPlaced.OrderId,
				orderPlaced.CustomerId,
				200m,
				"EUR",
				"SUMMER10"),
			commandHandler.Received);
	}

	private sealed class CapturingHandler : ICommandHandler<EvaluateOrderDiscountCommand>
	{
		public EvaluateOrderDiscountCommand? Received { get; private set; }

		public Task Handle(
			EvaluateOrderDiscountCommand command,
			CancellationToken cancellationToken = default)
		{
			Received = command;

			return Task.CompletedTask;
		}
	}
}
