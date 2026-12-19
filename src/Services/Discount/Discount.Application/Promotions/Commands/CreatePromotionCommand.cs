using Discount.Domain.Enums;

namespace Discount.Application.Promotions.Commands;

/// <param name="Currency">Required for a fixed amount and for a minimum order amount.</param>
/// <param name="StartsOnUtc">Defaults to now.</param>
/// <param name="EndsOnUtc">No end when null.</param>
public sealed record CreatePromotionCommand(
	string Name,
	DiscountType DiscountType,
	decimal Value,
	string? Currency,
	DateTime? StartsOnUtc,
	DateTime? EndsOnUtc,
	decimal? MinimumOrderAmount);
