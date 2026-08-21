namespace OrderManagement.Domain.ValueObjects;

public sealed class Address : IEquatable<Address>
{
	public string Country { get; private set; }

	public string City { get; private set; }

	public string Street { get; private set; }

	public string PostalCode { get; private set; }

	private Address()
	{
		Country = null!;
		City = null!;
		Street = null!;
		PostalCode = null!;
	}

	private Address(
		string country,
		string city,
		string street,
		string postalCode)
	{
		if (string.IsNullOrWhiteSpace(country))
			throw new ArgumentException(
				"Country is required.",
				nameof(country));

		if (string.IsNullOrWhiteSpace(city))
			throw new ArgumentException(
				"City is required.",
				nameof(city));

		if (string.IsNullOrWhiteSpace(street))
			throw new ArgumentException(
				"Street is required.",
				nameof(street));

		if (string.IsNullOrWhiteSpace(postalCode))
			throw new ArgumentException(
				"Postal code is required.",
				nameof(postalCode));

		Country = country;
		City = city;
		Street = street;
		PostalCode = postalCode;
	}

	public static Address Create(
		string country,
		string city,
		string street,
		string postalCode)
	{
		return new Address(
			country,
			city,
			street,
			postalCode);
	}

	public bool Equals(Address? other)
	{
		if (other is null)
			return false;

		return Country == other.Country &&
			   City == other.City &&
			   Street == other.Street &&
			   PostalCode == other.PostalCode;
	}

	public override bool Equals(object? obj)
	{
		return Equals(obj as Address);
	}

	public override int GetHashCode()
	{
		return HashCode.Combine(
			Country,
			City,
			Street,
			PostalCode);
	}

	public static bool operator ==(
		Address? left,
		Address? right)
	{
		return Equals(left, right);
	}

	public static bool operator !=(
		Address? left,
		Address? right)
	{
		return !Equals(left, right);
	}
}