using BuildingBlocks.Domain;

namespace Discount.Domain.ValueObjects;

/// <summary>
/// The time a coupon or promotion can be used: from <see cref="StartsOnUtc"/> (inclusive)
/// until <see cref="EndsOnUtc"/> (exclusive), or forever when it has no end.
/// </summary>
public sealed class ValidityPeriod : ValueObject
{
	private ValidityPeriod()
	{
	}

	private ValidityPeriod(
		DateTime startsOnUtc,
		DateTime? endsOnUtc)
	{
		StartsOnUtc = startsOnUtc;
		EndsOnUtc = endsOnUtc;
	}

	public DateTime StartsOnUtc { get; private set; }

	public DateTime? EndsOnUtc { get; private set; }

	public static ValidityPeriod Create(
		DateTime startsOnUtc,
		DateTime? endsOnUtc = null)
	{
		if (startsOnUtc.Kind != DateTimeKind.Utc)
			throw new ArgumentException(
				"Start must be a UTC time.",
				nameof(startsOnUtc));

		if (endsOnUtc is { Kind: not DateTimeKind.Utc })
			throw new ArgumentException(
				"End must be a UTC time.",
				nameof(endsOnUtc));

		if (endsOnUtc <= startsOnUtc)
			throw new ArgumentException(
				"End must be after start.",
				nameof(endsOnUtc));

		return new ValidityPeriod(
			startsOnUtc,
			endsOnUtc);
	}

	public bool HasStarted(DateTime nowUtc)
	{
		return nowUtc >= StartsOnUtc;
	}

	public bool HasEnded(DateTime nowUtc)
	{
		return nowUtc >= EndsOnUtc;
	}

	public bool Contains(DateTime nowUtc)
	{
		return HasStarted(nowUtc) && !HasEnded(nowUtc);
	}

	protected override IEnumerable<object?> GetEqualityComponents()
	{
		yield return StartsOnUtc;
		yield return EndsOnUtc;
	}
}
