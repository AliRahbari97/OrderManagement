using BuildingBlocks.Contracts.Discount;
using BuildingBlocks.Domain;
using BuildingBlocks.Messaging;
using Discount.Domain.Entities.Evaluations;
using Discount.Domain.Events;

namespace Discount.Application.Evaluations.IntegrationEvents;

public static class DiscountIntegrationEvents
{
	public static OutgoingMessage? ToOutgoingMessage(
		IDomainEvent domainEvent,
		DiscountEvaluation evaluation,
		DateTime occurredOnUtc)
	{
		var correlationId = evaluation.OrderId.ToString();

		return domainEvent switch
		{
			DiscountAppliedDomainEvent => OutgoingMessage.Create(
				new DiscountAppliedV1(
					evaluation.OrderId,
					evaluation.Discount.Amount,
					evaluation.Discount.Currency,
					evaluation.AppliedCouponCode,
					evaluation.Description),
				occurredOnUtc,
				correlationId),

			CouponRejectedDomainEvent rejected => OutgoingMessage.Create(
				new CouponRejectedV1(
					evaluation.OrderId,
					evaluation.RequestedCouponCode ?? string.Empty,
					rejected.Reason),
				occurredOnUtc,
				correlationId),

			_ => null
		};
	}
}
