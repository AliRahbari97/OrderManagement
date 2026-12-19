using BuildingBlocks.Application.Commands;
using Ordering.Application.Interfaces;

namespace Ordering.Application.Orders.Commands;

public sealed class RejectOrderCouponCommandHandler : ICommandHandler<RejectOrderCouponCommand>
{
	private readonly IOrderRepository _orderRepository;

	public RejectOrderCouponCommandHandler(
		IOrderRepository orderRepository)
	{
		_orderRepository = orderRepository;
	}

	public async Task Handle(
		RejectOrderCouponCommand command,
		CancellationToken cancellationToken = default)
	{
		var order = await _orderRepository.GetRequiredAsync(
			command.OrderId,
			cancellationToken);

		order.RejectCoupon(command.Reason);
	}
}
