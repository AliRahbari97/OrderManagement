using Accounting.Domain.ValueObjects;

namespace Accounting.Domain.Tests;

public class InvoiceNumberTests
{
	[Fact]
	public void Create_ShouldFormatYearAndPaddedSequence()
	{
		var number = InvoiceNumber.Create(2026, 123);

		Assert.Equal("INV-2026-000123", number.Value);
	}

	[Theory]
	[InlineData(1999, 1)]
	[InlineData(2026, 0)]
	[InlineData(2026, 1_000_000)]
	public void Create_WithInvalidParts_ShouldThrow(int year, long sequence)
	{
		Assert.Throws<ArgumentOutOfRangeException>(
			() => InvoiceNumber.Create(year, sequence));
	}

	[Fact]
	public void From_ShouldAcceptValidNumber()
	{
		Assert.Equal(
			InvoiceNumber.Create(2026, 42),
			InvoiceNumber.From("INV-2026-000042"));
	}

	[Theory]
	[InlineData("")]
	[InlineData("INV-26-000042")]
	[InlineData("2026-000042")]
	public void From_WithInvalidFormat_ShouldThrow(string value)
	{
		Assert.Throws<ArgumentException>(
			() => InvoiceNumber.From(value));
	}
}
