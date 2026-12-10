using BuildingBlocks.Domain;

namespace Ordering.Domain.ValueObjects;

public sealed class AppliedDiscount : ValueObject
{
	public Money Amount { get; private set; }

	public string? CouponCode { get; private set; }

	public string Description { get; private set; }

	private AppliedDiscount()
	{
		Amount = null!;
		Description = null!;
	}

	private AppliedDiscount(
		Money amount,
		string? couponCode,
		string description)
	{
		Amount = amount;
		CouponCode = couponCode;
		Description = description;
	}

	public static AppliedDiscount Create(
		Money amount,
		string? couponCode,
		string description)
	{
		ArgumentNullException.ThrowIfNull(amount);

		if (string.IsNullOrWhiteSpace(description))
			throw new ArgumentException(
				"Description is required.",
				nameof(description));

		return new AppliedDiscount(
			amount,
			CouponCodeFormat.Normalize(couponCode),
			description.Trim());
	}

	public static AppliedDiscount None(string currency)
	{
		return new AppliedDiscount(
			Money.Zero(currency),
			null,
			"No discount");
	}

	protected override IEnumerable<object?> GetEqualityComponents()
	{
		yield return Amount;
		yield return CouponCode;
		yield return Description;
	}
}
