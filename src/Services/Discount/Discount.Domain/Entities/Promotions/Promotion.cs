using BuildingBlocks.Domain;
using Discount.Domain.ValueObjects;

namespace Discount.Domain.Entities.Promotions;

/// <summary>
/// An automatic discount that applies without a coupon, for example 10% off orders above 100 EUR.
/// </summary>
public class Promotion : AggregateRoot<Guid>
{
	public const int MaxNameLength = 200;

	private Promotion()
	{
		Name = null!;
		Value = null!;
		Validity = null!;
	}

	public string Name { get; private set; }

	public DiscountValue Value { get; private set; }

	public ValidityPeriod Validity { get; private set; }

	public Money? MinimumOrderAmount { get; private set; }

	public bool IsActive { get; private set; }

	public DateTime CreatedOnUtc { get; private set; }

	public static Promotion Create(
		string name,
		DiscountValue value,
		ValidityPeriod validity,
		Money? minimumOrderAmount,
		DateTime createdOnUtc)
	{
		ArgumentNullException.ThrowIfNull(value);
		ArgumentNullException.ThrowIfNull(validity);

		if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > MaxNameLength)
			throw new ArgumentException(
				$"Name is required and can have at most {MaxNameLength} characters.",
				nameof(name));

		DiscountRules.EnsureMinimumMatchesCurrency(value, minimumOrderAmount);

		return new Promotion
		{
			Id = Guid.CreateVersion7(),
			Name = name.Trim(),
			Value = value,
			Validity = validity,
			MinimumOrderAmount = minimumOrderAmount,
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

	public bool AppliesTo(
		Money subtotal,
		DateTime nowUtc)
	{
		ArgumentNullException.ThrowIfNull(subtotal);

		return IsActive
			&& Validity.Contains(nowUtc)
			&& DiscountRules.CanApplyTo(Value, MinimumOrderAmount, subtotal.Currency)
			&& (MinimumOrderAmount is null || !MinimumOrderAmount.IsGreaterThan(subtotal));
	}

	public Money CalculateDiscount(Money subtotal)
	{
		return Value.CalculateFor(subtotal);
	}
}
