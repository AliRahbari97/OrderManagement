namespace Discount.Domain.Entities.Coupons;

public sealed record CouponEligibility
{
	public static readonly CouponEligibility Eligible = new((string?)null);

	private CouponEligibility(string? rejectionReason)
	{
		RejectionReason = rejectionReason;
	}

	public string? RejectionReason { get; }

	public bool IsEligible => RejectionReason is null;

	public static CouponEligibility Rejected(string reason)
	{
		if (string.IsNullOrWhiteSpace(reason))
			throw new ArgumentException(
				"Reason is required.",
				nameof(reason));

		return new CouponEligibility(reason);
	}
}
