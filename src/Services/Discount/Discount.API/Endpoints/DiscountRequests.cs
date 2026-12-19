using Discount.Domain.Enums;

namespace Discount.API.Endpoints;

/// <param name="Currency">Required for a fixed amount and for a minimum order amount.</param>
/// <param name="StartsOn">Defaults to now.</param>
/// <param name="EndsOn">No end when omitted.</param>
public sealed record CreateCouponRequest(
	string Code,
	string Description,
	DiscountType DiscountType,
	decimal Value,
	string? Currency,
	DateTimeOffset? StartsOn,
	DateTimeOffset? EndsOn,
	decimal? MinimumOrderAmount,
	int? MaxRedemptions,
	int? MaxRedemptionsPerCustomer);

/// <param name="Currency">Required for a fixed amount and for a minimum order amount.</param>
/// <param name="StartsOn">Defaults to now.</param>
/// <param name="EndsOn">No end when omitted.</param>
public sealed record CreatePromotionRequest(
	string Name,
	DiscountType DiscountType,
	decimal Value,
	string? Currency,
	DateTimeOffset? StartsOn,
	DateTimeOffset? EndsOn,
	decimal? MinimumOrderAmount);

public sealed record CouponCreatedResponse(
	Guid CouponId);

public sealed record PromotionCreatedResponse(
	Guid PromotionId);
