using BuildingBlocks.Domain;
using Discount.Domain.Enums;
using Discount.Domain.ValueObjects;

namespace Discount.Application.Common;

/// <summary>Builds the value objects shared by coupon and promotion commands from plain input.</summary>
internal static class DiscountInput
{
	public static DiscountValue ToDiscountValue(
		DiscountType type,
		decimal value,
		string? currency)
	{
		return type switch
		{
			DiscountType.Percentage => DiscountValue.Percentage(value),
			DiscountType.FixedAmount => DiscountValue.FixedAmount(
				Money.Create(value, RequireCurrency(currency, "A fixed discount"))),
			_ => throw new ArgumentOutOfRangeException(
				nameof(type),
				$"Unknown discount type '{type}'.")
		};
	}

	public static Money? ToMinimumOrderAmount(
		decimal? minimumOrderAmount,
		string? currency)
	{
		return minimumOrderAmount is null
			? null
			: Money.Create(minimumOrderAmount.Value, RequireCurrency(currency, "A minimum order amount"));
	}

	public static ValidityPeriod ToValidityPeriod(
		DateTime? startsOnUtc,
		DateTime? endsOnUtc,
		DateTime nowUtc)
	{
		return ValidityPeriod.Create(
			startsOnUtc ?? nowUtc,
			endsOnUtc);
	}

	private static string RequireCurrency(
		string? currency,
		string what)
	{
		return string.IsNullOrWhiteSpace(currency)
			? throw new ArgumentException($"{what} needs a currency.", nameof(currency))
			: currency;
	}
}
