using BuildingBlocks.Contracts.Ordering;
using BuildingBlocks.Domain;
using BuildingBlocks.Messaging;
using Ordering.Domain.Entities.Orders;
using Ordering.Domain.Events;

namespace Ordering.Application.Orders.IntegrationEvents;

public static class OrderIntegrationEvents
{
	public static OutgoingMessage? ToOutgoingMessage(
		IDomainEvent domainEvent,
		Order order,
		DateTime occurredOnUtc)
	{
		var correlationId = order.Id.ToString();

		return domainEvent switch
		{
			OrderPlacedDomainEvent => OutgoingMessage.Create(
				new OrderPlacedV1(
					order.Id,
					order.CustomerId,
					order.Currency,
					order.Subtotal.Amount,
					order.CouponCode,
					LinesOf(order)),
				occurredOnUtc,
				correlationId),

			OrderConfirmedDomainEvent => OutgoingMessage.Create(
				new OrderConfirmedV1(
					order.Id,
					order.CustomerId,
					order.Currency,
					order.Subtotal.Amount,
					order.Discount.Amount,
					order.Total.Amount,
					order.AppliedDiscount?.CouponCode,
					LinesOf(order)),
				occurredOnUtc,
				correlationId),

			OrderRejectedDomainEvent rejected => OutgoingMessage.Create(
				new OrderRejectedV1(
					order.Id,
					order.CustomerId,
					rejected.Reason),
				occurredOnUtc,
				correlationId),

			OrderCancelledDomainEvent cancelled => OutgoingMessage.Create(
				new OrderCancelledV1(
					order.Id,
					order.CustomerId,
					cancelled.WasConfirmed),
				occurredOnUtc,
				correlationId),

			_ => null
		};
	}

	private static IReadOnlyList<OrderLineV1> LinesOf(Order order)
	{
		return order.Items
			.Select(item => new OrderLineV1(
				item.ProductId,
				item.UnitPrice.Amount,
				item.Quantity))
			.ToList();
	}
}
