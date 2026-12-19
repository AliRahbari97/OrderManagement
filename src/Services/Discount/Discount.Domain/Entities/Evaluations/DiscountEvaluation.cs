using BuildingBlocks.Domain;
using Discount.Domain.Enums;
using Discount.Domain.Events;
using Discount.Domain.Services;

namespace Discount.Domain.Entities.Evaluations;

/// <summary>
/// The discount decided for one order. There is at most one per order, which makes evaluating an order
/// idempotent: a redelivered OrderPlaced message finds the evaluation and does nothing.
/// It also records why an order got its discount.
/// </summary>
public class DiscountEvaluation : AggregateRoot<Guid>
{
	private DiscountEvaluation()
	{
		Subtotal = null!;
		Discount = null!;
		Description = null!;
	}

	public Guid OrderId { get; private set; }

	public Guid CustomerId { get; private set; }

	public Money Subtotal { get; private set; }

	public string? RequestedCouponCode { get; private set; }

	public EvaluationOutcome Outcome { get; private set; }

	public Money Discount { get; private set; }

	public string Description { get; private set; }

	public Guid? CouponId { get; private set; }

	public string? AppliedCouponCode { get; private set; }

	public Guid? PromotionId { get; private set; }

	public string? RejectionReason { get; private set; }

	public DateTime EvaluatedOnUtc { get; private set; }

	public static DiscountEvaluation Record(
		OrderSnapshot order,
		DiscountDecision decision,
		DateTime evaluatedOnUtc)
	{
		ArgumentNullException.ThrowIfNull(order);
		ArgumentNullException.ThrowIfNull(decision);

		var evaluation = new DiscountEvaluation
		{
			Id = Guid.CreateVersion7(),
			OrderId = order.OrderId,
			CustomerId = order.CustomerId,
			Subtotal = order.Subtotal,
			RequestedCouponCode = order.CouponCode,
			Outcome = decision.IsRejected
				? EvaluationOutcome.CouponRejected
				: EvaluationOutcome.Applied,
			Discount = decision.Amount,
			Description = decision.Description,
			CouponId = decision.Coupon?.Id,
			AppliedCouponCode = decision.Coupon?.Code.Value,
			PromotionId = decision.Promotion?.Id,
			RejectionReason = decision.RejectionReason,
			EvaluatedOnUtc = evaluatedOnUtc
		};

		evaluation.RaiseDomainEvent(decision.IsRejected
			? new CouponRejectedDomainEvent(evaluation.Id, evaluation.OrderId, decision.RejectionReason!)
			: new DiscountAppliedDomainEvent(evaluation.Id, evaluation.OrderId));

		return evaluation;
	}
}
