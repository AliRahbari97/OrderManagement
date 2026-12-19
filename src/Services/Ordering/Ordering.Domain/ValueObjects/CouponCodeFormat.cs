namespace Ordering.Domain.ValueObjects;

public static class CouponCodeFormat
{
	public static string? Normalize(string? couponCode)
	{
		return string.IsNullOrWhiteSpace(couponCode)
			? null
			: couponCode.Trim().ToUpperInvariant();
	}
}
