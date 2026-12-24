namespace Discount.Application.Queries;

public sealed record DiscountValueDto(
	string Type,
	decimal Value,
	string? Currency);

public sealed record MoneyDto(
	decimal Amount,
	string Currency);

public sealed record CouponDto(
	Guid Id,
	string Code,
	string Description,
	DiscountValueDto Discount,
	DateTime StartsOnUtc,
	DateTime? EndsOnUtc,
	MoneyDto? MinimumOrderAmount,
	int? MaxRedemptions,
	int? MaxRedemptionsPerCustomer,
	int RedemptionCount,
	bool IsActive,
	DateTime CreatedOnUtc);

public sealed record PromotionDto(
	Guid Id,
	string Name,
	DiscountValueDto Discount,
	DateTime StartsOnUtc,
	DateTime? EndsOnUtc,
	MoneyDto? MinimumOrderAmount,
	bool IsActive,
	DateTime CreatedOnUtc);

public sealed record DiscountEvaluationDto(
	Guid Id,
	Guid OrderId,
	Guid CustomerId,
	string Outcome,
	string Currency,
	decimal Subtotal,
	decimal Discount,
	string Description,
	string? RequestedCouponCode,
	string? AppliedCouponCode,
	Guid? PromotionId,
	string? RejectionReason,
	DateTime EvaluatedOnUtc,
	DateTime? OrderCancelledOnUtc);
