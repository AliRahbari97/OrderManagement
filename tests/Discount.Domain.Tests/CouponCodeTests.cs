using Discount.Domain.ValueObjects;

namespace Discount.Domain.Tests;

public class CouponCodeTests
{
	[Fact]
	public void Create_ShouldTrimAndUpperCase()
	{
		Assert.Equal("SUMMER-10", CouponCode.Create("  summer-10 ").Value);
	}

	[Theory]
	[InlineData("")]
	[InlineData("AB")]
	[InlineData("WITH SPACE")]
	[InlineData("BAD!")]
	public void Create_WithInvalidCode_ShouldThrow(string value)
	{
		Assert.Throws<ArgumentException>(() => CouponCode.Create(value));
	}

	[Fact]
	public void Create_LongerThanMaxLength_ShouldThrow()
	{
		Assert.Throws<ArgumentException>(
			() => CouponCode.Create(new string('A', CouponCode.MaxLength + 1)));
	}

	[Fact]
	public void TryCreate_WithInvalidCode_ShouldReturnFalse()
	{
		Assert.False(CouponCode.TryCreate("x y", out var code));
		Assert.Null(code);
	}

	[Fact]
	public void Codes_ShouldBeEqualIgnoringCase()
	{
		Assert.Equal(CouponCode.Create("summer10"), CouponCode.Create("SUMMER10"));
	}
}
