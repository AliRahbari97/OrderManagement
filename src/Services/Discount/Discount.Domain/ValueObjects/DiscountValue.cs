using BuildingBlocks.Domain;
using Discount.Domain.Enums;

namespace Discount.Domain.ValueObjects;

/// <summary>
/// How much a coupon or promotion takes off: a percentage of the subtotal, or a fixed amount in one currency.
/// </summary>
public sealed class DiscountValue : ValueObject
{
	public const decimal MaxPercentage = 100m;

	private DiscountValue()
	{
	}

	private DiscountValue(
		DiscountType type,
		decimal amount,
		string? currency)
	{
		Type = type;
		Amount = amount;
		Currency = currency;
	}

	public DiscountType Type { get; private set; }

	/// <summary>The percentage for <see cref="DiscountType.Percentage"/>, the money amount for <see cref="DiscountType.FixedAmount"/>.</summary>
	public decimal Amount { get; private set; }

	/// <summary>Set only for <see cref="DiscountType.FixedAmount"/>.</summary>
	public string? Currency { get; private set; }

	public static DiscountValue Percentage(decimal percentage)
	{
		if (percentage is <= 0m or > MaxPercentage)
			throw new ArgumentOutOfRangeException(
				nameof(percentage),
				$"Percentage must be greater than 0 and at most {MaxPercentage}.");

		return new DiscountValue(
			DiscountType.Percentage,
			percentage,
			null);
	}

	public static DiscountValue FixedAmount(Money amount)
	{
		ArgumentNullException.ThrowIfNull(amount);

		if (amount.IsZero)
			throw new ArgumentException(
				"A fixed discount must be greater than zero.",
				nameof(amount));

		return new DiscountValue(
			DiscountType.FixedAmount,
			amount.Amount,
			amount.Currency);
	}

	public bool CanApplyTo(string currency)
	{
		return Type == DiscountType.Percentage || Currency == currency;
	}

	/// <summary>
	/// The discount for an order subtotal, rounded to cents and never more than the subtotal.
	/// </summary>
	public Money CalculateFor(Money subtotal)
	{
		ArgumentNullException.ThrowIfNull(subtotal);

		if (!CanApplyTo(subtotal.Currency))
			throw new DomainException(
				$"A {Currency} discount cannot be applied to a {subtotal.Currency} order.");

		var amount = Type == DiscountType.Percentage
			? Math.Round(subtotal.Amount * Amount / 100m, 2, MidpointRounding.AwayFromZero)
			: Amount;

		return Money.Create(
			Math.Min(amount, subtotal.Amount),
			subtotal.Currency);
	}

	public override string ToString()
	{
		return Type == DiscountType.Percentage
			? $"{Amount:0.##}% off"
			: $"{Amount:0.00} {Currency} off";
	}

	protected override IEnumerable<object?> GetEqualityComponents()
	{
		yield return Type;
		yield return Amount;
		yield return Currency;
	}
}
