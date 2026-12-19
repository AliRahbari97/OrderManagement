using BuildingBlocks.Domain;
using Discount.Domain.ValueObjects;

namespace Discount.Domain;

/// <summary>Currency rules shared by coupons and promotions.</summary>
internal static class DiscountRules
{
	public static void EnsureMinimumMatchesCurrency(
		DiscountValue value,
		Money? minimumOrderAmount)
	{
		if (minimumOrderAmount is not null && value.Currency is not null && value.Currency != minimumOrderAmount.Currency)
			throw new DomainException(
				$"The minimum order amount is in {minimumOrderAmount.Currency} but the discount is in {value.Currency}.");
	}

	public static bool CanApplyTo(
		DiscountValue value,
		Money? minimumOrderAmount,
		string currency)
	{
		return value.CanApplyTo(currency)
			&& (minimumOrderAmount is null || minimumOrderAmount.Currency == currency);
	}
}
