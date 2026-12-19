using Discount.Domain.Enums;

namespace Discount.Application.Coupons.Commands;

/// <param name="Currency">Required for a fixed amount and for a minimum order amount.</param>
/// <param name="StartsOnUtc">Defaults to now.</param>
/// <param name="EndsOnUtc">No end when null.</param>
public sealed record CreateCouponCommand(
	string Code,
	string Description,
	DiscountType DiscountType,
	decimal Value,
	string? Currency,
	DateTime? StartsOnUtc,
	DateTime? EndsOnUtc,
	decimal? MinimumOrderAmount,
	int? MaxRedemptions,
	int? MaxRedemptionsPerCustomer);
