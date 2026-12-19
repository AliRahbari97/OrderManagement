using BuildingBlocks.Domain;
using Discount.Domain.Entities.Coupons;
using Discount.Domain.Entities.Promotions;

namespace Discount.Domain.Services;

/// <summary>The result of <see cref="DiscountCalculator"/>: one winning discount, no discount, or a rejected coupon.</summary>
public sealed class DiscountDecision
{
	public const string NoDiscountDescription = "No discount";

	private DiscountDecision(
		Money amount,
		string description,
		Coupon? coupon,
		Promotion? promotion,
		string? rejectionReason)
	{
		Amount = amount;
		Description = description;
		Coupon = coupon;
		Promotion = promotion;
		RejectionReason = rejectionReason;
	}

	public Money Amount { get; }

	public string Description { get; }

	/// <summary>The coupon to redeem, when a coupon won.</summary>
	public Coupon? Coupon { get; }

	/// <summary>The promotion that won, if any.</summary>
	public Promotion? Promotion { get; }

	public string? RejectionReason { get; }

	public bool IsRejected => RejectionReason is not null;

	internal static DiscountDecision Rejected(
		string currency,
		string reason)
	{
		return new DiscountDecision(
			Money.Zero(currency),
			"Coupon rejected",
			null,
			null,
			reason);
	}

	internal static DiscountDecision NoDiscount(string currency)
	{
		return new DiscountDecision(
			Money.Zero(currency),
			NoDiscountDescription,
			null,
			null,
			null);
	}

	internal static DiscountDecision FromCoupon(
		Coupon coupon,
		Money amount)
	{
		return new DiscountDecision(
			amount,
			coupon.Description,
			coupon,
			null,
			null);
	}

	internal static DiscountDecision FromPromotion(
		Promotion promotion,
		Money amount)
	{
		return new DiscountDecision(
			amount,
			promotion.Name,
			null,
			promotion,
			null);
	}
}
