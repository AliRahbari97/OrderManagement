using Discount.Domain.ValueObjects;
using static Discount.Domain.Tests.DiscountTestData;

namespace Discount.Domain.Tests;

public class ValidityPeriodTests
{
	[Fact]
	public void Contains_ShouldIncludeStartAndExcludeEnd()
	{
		var period = ValidityPeriod.Create(Now, Now.AddDays(1));

		Assert.False(period.Contains(Now.AddTicks(-1)));
		Assert.True(period.Contains(Now));
		Assert.True(period.Contains(Now.AddDays(1).AddTicks(-1)));
		Assert.False(period.Contains(Now.AddDays(1)));
	}

	[Fact]
	public void WithoutEnd_ShouldNeverExpire()
	{
		var period = ValidityPeriod.Create(Now);

		Assert.True(period.Contains(Now.AddYears(50)));
	}

	[Fact]
	public void EndBeforeStart_ShouldThrow()
	{
		Assert.Throws<ArgumentException>(() => ValidityPeriod.Create(Now, Now));
	}

	[Fact]
	public void NonUtcTimes_ShouldThrow()
	{
		Assert.Throws<ArgumentException>(
			() => ValidityPeriod.Create(new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Local)));
	}
}
