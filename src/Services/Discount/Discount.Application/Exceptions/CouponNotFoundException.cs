namespace Discount.Application.Exceptions;

public sealed class CouponNotFoundException : Exception
{
	public CouponNotFoundException(Guid couponId)
		: base($"Coupon '{couponId}' was not found.")
	{
		CouponId = couponId;
	}

	public Guid CouponId { get; }
}
