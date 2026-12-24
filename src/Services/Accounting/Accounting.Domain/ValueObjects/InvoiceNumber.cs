using BuildingBlocks.Domain;

namespace Accounting.Domain.ValueObjects;

public sealed class InvoiceNumber : ValueObject
{
	/// <summary>The numbering series: invoice numbers are gap-free per series and year.</summary>
	public const string Series = "INV";

	private InvoiceNumber(string value)
	{
		Value = value;
	}

	public string Value { get; }

	public static InvoiceNumber Create(
		int year,
		long sequence)
	{
		return new InvoiceNumber(DocumentNumberFormat.Format(Series, year, sequence));
	}

	public static InvoiceNumber From(string value)
	{
		if (!DocumentNumberFormat.IsValid(Series, value))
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
}
