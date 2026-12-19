using BuildingBlocks.Application.Commands;
using BuildingBlocks.Contracts.Discount;
using BuildingBlocks.Messaging;
using Ordering.Application.Orders.Commands;

namespace Ordering.Application.Orders.IntegrationEvents;

public sealed class CouponRejectedHandler : IIntegrationEventHandler<CouponRejectedV1>
{
	private readonly ICommandHandler<RejectOrderCouponCommand> _commandHandler;

	public CouponRejectedHandler(
		ICommandHandler<RejectOrderCouponCommand> commandHandler)
	{
		_commandHandler = commandHandler;
	}

	public Task HandleAsync(
		CouponRejectedV1 integrationEvent,
		IncomingMessageContext context,
		CancellationToken cancellationToken = default)
	{
		return _commandHandler.Handle(
			new RejectOrderCouponCommand(
				integrationEvent.OrderId,
				integrationEvent.Reason),
			cancellationToken);
	}
}
