using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;
using BuildingBlocks.Domain;

namespace Discount.Domain.ValueObjects;

public sealed partial class CouponCode : ValueObject
{
	public const int MinLength = 3;
	public const int MaxLength = 50;

	private CouponCode(string value)
	{
		Value = value;
	}

	public string Value { get; }

	public static CouponCode Create(string value)
	{
		if (!TryCreate(value, out var code))
			throw new ArgumentException(
				$"Coupon code must be {MinLength} to {MaxLength} letters, digits, '-' or '_'.",
				nameof(value));

		return code;
	}

	public static bool TryCreate(
		string? value,
		[NotNullWhen(true)] out CouponCode? code)
	{
		code = null;

		if (string.IsNullOrWhiteSpace(value))
			return false;

		var normalized = value.Trim().ToUpperInvariant();

		if (!Format().IsMatch(normalized))
			return false;

		code = new CouponCode(normalized);

		return true;
	}

	public override string ToString()
	{
		return Value;
	}

	protected override IEnumerable<object?> GetEqualityComponents()
	{
		yield return Value;
	}

	[GeneratedRegex(@"^[A-Z0-9_-]{3,50}$")]
	private static partial Regex Format();
}
