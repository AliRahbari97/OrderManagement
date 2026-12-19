using System.Text.RegularExpressions;
using BuildingBlocks.Domain;

namespace Accounting.Domain.ValueObjects;

public sealed partial class InvoiceNumber : ValueObject
{
	private InvoiceNumber(string value)
	{
		Value = value;
	}

	public string Value { get; }

	public static InvoiceNumber Create(
		int year,
		long sequence)
	{
		if (year is < 2000 or > 9999)
			throw new ArgumentOutOfRangeException(
				nameof(year),
				"Year must have four digits.");

		if (sequence is < 1 or > 999_999)
			throw new ArgumentOutOfRangeException(
				nameof(sequence),
				"Sequence must be between 1 and 999999.");

		return new InvoiceNumber($"INV-{year}-{sequence:D6}");
	}

	public static InvoiceNumber From(string value)
	{
		if (string.IsNullOrWhiteSpace(value) || !Format().IsMatch(value))
			throw new ArgumentException(
				$"'{value}' is not a valid invoice number.",
				nameof(value));

		return new InvoiceNumber(value);
	}

	public override string ToString()
	{
		return Value;
	}

	protected override IEnumerable<object?> GetEqualityComponents()
	{
		yield return Value;
	}

	[GeneratedRegex(@"^INV-\d{4}-\d{6}$")]
	private static partial Regex Format();
}
