using BuildingBlocks.Domain;

namespace Accounting.Domain.ValueObjects;

public sealed class CreditNoteNumber : ValueObject
{
	/// <summary>The numbering series: credit note numbers are gap-free per series and year.</summary>
	public const string Series = "CN";

	private CreditNoteNumber(string value)
	{
		Value = value;
	}

	public string Value { get; }

	public static CreditNoteNumber Create(
		int year,
		long sequence)
	{
		return new CreditNoteNumber(DocumentNumberFormat.Format(Series, year, sequence));
	}

	public static CreditNoteNumber From(string value)
	{
		if (!DocumentNumberFormat.IsValid(Series, value))
			throw new ArgumentException(
				$"'{value}' is not a valid credit note number.",
				nameof(value));

		return new CreditNoteNumber(value);
	}

	public override string ToString()
	{
		return Value;
	}

	protected override IEnumerable<object?> GetEqualityComponents()
	{
		yield return Value;
	}
}
