using System.Text.RegularExpressions;

namespace Accounting.Domain.ValueObjects;

/// <summary>
/// The shape shared by every numbered financial document: <c>PREFIX-YYYY-NNNNNN</c>, numbered
/// without gaps per prefix and year.
/// </summary>
internal static class DocumentNumberFormat
{
	public const long MaxSequence = 999_999;

	public static string Format(
		string prefix,
		int year,
		long sequence)
	{
		if (year is < 2000 or > 9999)
			throw new ArgumentOutOfRangeException(
				nameof(year),
				"Year must have four digits.");

		if (sequence is < 1 or > MaxSequence)
			throw new ArgumentOutOfRangeException(
				nameof(sequence),
				$"Sequence must be between 1 and {MaxSequence}.");

		return $"{prefix}-{year}-{sequence:D6}";
	}

	public static bool IsValid(
		string prefix,
		string? value)
	{
		return !string.IsNullOrWhiteSpace(value)
			&& Regex.IsMatch(value, $@"^{Regex.Escape(prefix)}-\d{{4}}-\d{{6}}$");
	}
}
