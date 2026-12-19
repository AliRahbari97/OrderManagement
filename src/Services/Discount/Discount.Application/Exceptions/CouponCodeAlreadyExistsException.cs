namespace Discount.Application.Exceptions;

public sealed class CouponCodeAlreadyExistsException : Exception
{
	public CouponCodeAlreadyExistsException(string code)
		: base($"A coupon with code '{code}' already exists.")
	{
		Code = code;
	}

	public string Code { get; }
}
