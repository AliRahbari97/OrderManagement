namespace BuildingBlocks.Domain;

public sealed class Money : ValueObject
{
	public decimal Amount { get; private set; }

	public string Currency { get; private set; }

	private Money()
	{
		Currency = null!;
	}

	private Money(
		decimal amount,
		string currency)
	{
		Amount = amount;
		Currency = currency;
	}

	public static Money Create(
		decimal amount,
		string currency)
	{
		if (amount < 0)
			throw new ArgumentException(
				"Amount cannot be negative.",
				nameof(amount));

		if (string.IsNullOrWhiteSpace(currency) || currency.Trim().Length != 3)
			throw new ArgumentException(
				"Currency must be a three-letter ISO code.",
				nameof(currency));

		return new Money(
			amount,
			currency.Trim().ToUpperInvariant());
	}

	public static Money Zero(string currency)
	{
		return Create(0m, currency);
	}

	public bool IsZero => Amount == 0m;

	public Money Add(Money other)
	{
		EnsureSameCurrency(other);

		return new Money(
			Amount + other.Amount,
			Currency);
	}

	public Money Subtract(Money other)
	{
		EnsureSameCurrency(other);

		if (other.Amount > Amount)
			throw new DomainException(
				"Subtraction would result in a negative amount.");

		return new Money(
			Amount - other.Amount,
			Currency);
	}

	public Money Multiply(int factor)
	{
		if (factor < 0)
			throw new ArgumentException(
				"Factor cannot be negative.",
				nameof(factor));

		return new Money(
			Amount * factor,
			Currency);
	}

	public bool IsGreaterThan(Money other)
	{
		EnsureSameCurrency(other);

		return Amount > other.Amount;
	}

	public static Money operator +(Money left, Money right) => left.Add(right);

	public static Money operator -(Money left, Money right) => left.Subtract(right);

	public static Money operator *(Money money, int factor) => money.Multiply(factor);

	public override string ToString()
	{
		return $"{Amount:0.00} {Currency}";
	}

	protected override IEnumerable<object?> GetEqualityComponents()
	{
		yield return Amount;
		yield return Currency;
	}

	private void EnsureSameCurrency(Money other)
	{
		if (other.Currency != Currency)
			throw new DomainException(
				$"Cannot combine {Currency} with {other.Currency}.");
	}
}
