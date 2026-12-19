using BuildingBlocks.Domain;

namespace Discount.Domain.Services;

/// <summary>What the Discount context needs to know about a placed order.</summary>
public sealed record OrderSnapshot
{
	public OrderSnapshot(
		Guid orderId,
		Guid customerId,
		Money subtotal,
		string? couponCode)
	{
		if (orderId == Guid.Empty)
			throw new ArgumentException(
				"OrderId is required.",
				nameof(orderId));

		if (customerId == Guid.Empty)
			throw new ArgumentException(
				"CustomerId is required.",
				nameof(customerId));

		OrderId = orderId;
		CustomerId = customerId;
		Subtotal = subtotal ?? throw new ArgumentNullException(nameof(subtotal));
		CouponCode = string.IsNullOrWhiteSpace(couponCode)
			? null
			: couponCode.Trim().ToUpperInvariant();
	}

	public Guid OrderId { get; }

	public Guid CustomerId { get; }

	public Money Subtotal { get; }

	/// <summary>The code the customer entered, normalized to upper case. It may not be a valid code.</summary>
	public string? CouponCode { get; }

	public string Currency => Subtotal.Currency;
}
