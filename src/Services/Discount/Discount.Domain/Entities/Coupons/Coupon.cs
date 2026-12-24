using BuildingBlocks.Domain;
using Discount.Domain.Enums;
using Discount.Domain.ValueObjects;

namespace Discount.Domain.Entities.Coupons;

public class Coupon : AggregateRoot<Guid>
{
	public const int MaxDescriptionLength = 200;

	private Coupon()
	{
		Code = null!;
		Description = null!;
		Value = null!;
		Validity = null!;
	}

	public CouponCode Code { get; private set; }

	public string Description { get; private set; }

	public DiscountValue Value { get; private set; }

	public ValidityPeriod Validity { get; private set; }

	public Money? MinimumOrderAmount { get; private set; }

	public int? MaxRedemptions { get; private set; }

	public int? MaxRedemptionsPerCustomer { get; private set; }

	public bool IsActive { get; private set; }

	/// <summary>
	/// Redemptions are a separate aggregate. This counter protects the global limit without loading them,
	/// and the coupon's row version turns concurrent redemptions into a conflict instead of an overrun.
	/// </summary>
	public int RedemptionCount { get; private set; }

	public DateTime CreatedOnUtc { get; private set; }

	public static Coupon Create(
		CouponCode code,
		string description,
		DiscountValue value,
		ValidityPeriod validity,
		Money? minimumOrderAmount,
		int? maxRedemptions,
		int? maxRedemptionsPerCustomer,
		DateTime createdOnUtc)
	{
		ArgumentNullException.ThrowIfNull(code);
		ArgumentNullException.ThrowIfNull(value);
		ArgumentNullException.ThrowIfNull(validity);

		if (string.IsNullOrWhiteSpace(description) || description.Trim().Length > MaxDescriptionLength)
			throw new ArgumentException(
				$"Description is required and can have at most {MaxDescriptionLength} characters.",
				nameof(description));

		if (maxRedemptions is < 1)
			throw new ArgumentOutOfRangeException(
				nameof(maxRedemptions),
				"Maximum redemptions must be at least 1.");

		if (maxRedemptionsPerCustomer is < 1)
			throw new ArgumentOutOfRangeException(
				nameof(maxRedemptionsPerCustomer),
				"Maximum redemptions per customer must be at least 1.");

		if (maxRedemptionsPerCustomer > maxRedemptions)
			throw new DomainException(
				"Maximum redemptions per customer cannot exceed the maximum redemptions.");

		DiscountRules.EnsureMinimumMatchesCurrency(value, minimumOrderAmount);

		return new Coupon
		{
			Id = Guid.CreateVersion7(),
			Code = code,
			Description = description.Trim(),
			Value = value,
			Validity = validity,
			MinimumOrderAmount = minimumOrderAmount,
			MaxRedemptions = maxRedemptions,
			MaxRedemptionsPerCustomer = maxRedemptionsPerCustomer,
			IsActive = true,
			CreatedOnUtc = createdOnUtc
		};
	}

	public void Activate()
	{
		IsActive = true;
	}

	public void Deactivate()
	{
		IsActive = false;
	}

	public CouponEligibility CheckEligibility(
		Money subtotal,
		int customerRedemptions,
		DateTime nowUtc)
	{
		ArgumentNullException.ThrowIfNull(subtotal);

		if (!IsActive)
			return Reject("is not active");

		if (!Validity.HasStarted(nowUtc))
			return Reject("is not valid yet");

		if (Validity.HasEnded(nowUtc))
			return Reject("has expired");

		if (!DiscountRules.CanApplyTo(Value, MinimumOrderAmount, subtotal.Currency))
			return Reject($"cannot be used for {subtotal.Currency} orders");

		if (MinimumOrderAmount is not null && MinimumOrderAmount.IsGreaterThan(subtotal))
			return Reject($"requires a minimum order amount of {MinimumOrderAmount}");

		if (RedemptionCount >= MaxRedemptions)
			return Reject("has reached its redemption limit");

		if (customerRedemptions >= MaxRedemptionsPerCustomer)
			return Reject("has already been used the maximum number of times by this customer");

		return CouponEligibility.Eligible;
	}

	public Money CalculateDiscount(Money subtotal)
	{
		return Value.CalculateFor(subtotal);
	}

	public CouponRedemption Redeem(
		Guid orderId,
		Guid customerId,
		Money subtotal,
		int customerRedemptions,
		DateTime nowUtc)
	{
		var eligibility = CheckEligibility(
			subtotal,
			customerRedemptions,
			nowUtc);

		if (!eligibility.IsEligible)
			throw new DomainException(eligibility.RejectionReason!);

		RedemptionCount++;

		return CouponRedemption.Create(
			Id,
			orderId,
			customerId,
			CalculateDiscount(subtotal),
			nowUtc);
	}

	/// <summary>
	/// Gives a redemption back, for example because its order was cancelled. The use no longer counts
	/// towards either limit. Releasing a redemption twice has no effect.
	/// </summary>
	public void ReleaseRedemption(
		CouponRedemption redemption,
		DateTime nowUtc)
	{
		ArgumentNullException.ThrowIfNull(redemption);

		if (redemption.CouponId != Id)
			throw new ArgumentException(
				"The redemption belongs to another coupon.",
				nameof(redemption));

		if (redemption.Status == RedemptionStatus.Released)
			return;

		redemption.Release(nowUtc);

		if (RedemptionCount > 0)
			RedemptionCount--;
	}

	private CouponEligibility Reject(string reason)
	{
		return CouponEligibility.Rejected($"Coupon '{Code}' {reason}.");
	}
}
