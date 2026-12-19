using BuildingBlocks.Application.Commands;
using BuildingBlocks.Application.Queries;
using Discount.Application.Coupons.Commands;
using Discount.Application.Promotions.Commands;
using Discount.Application.Queries;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Discount.API.Endpoints;

public static class DiscountEndpoints
{
	private const string GetCouponRouteName = "GetCoupon";
	private const string GetPromotionRouteName = "GetPromotion";

	public static IEndpointRouteBuilder MapDiscountEndpoints(this IEndpointRouteBuilder app)
	{
		var coupons = app.MapGroup("/api/coupons")
			.WithTags("Coupons");

		coupons.MapPost("/", CreateCoupon);
		coupons.MapGet("/", ListCoupons);
		coupons.MapGet("/{couponId:guid}", GetCoupon).WithName(GetCouponRouteName);
		coupons.MapPost("/{couponId:guid}/activate", ActivateCoupon);
		coupons.MapPost("/{couponId:guid}/deactivate", DeactivateCoupon);

		var promotions = app.MapGroup("/api/promotions")
			.WithTags("Promotions");

		promotions.MapPost("/", CreatePromotion);
		promotions.MapGet("/", ListPromotions);
		promotions.MapGet("/{promotionId:guid}", GetPromotion).WithName(GetPromotionRouteName);
		promotions.MapPost("/{promotionId:guid}/activate", ActivatePromotion);
		promotions.MapPost("/{promotionId:guid}/deactivate", DeactivatePromotion);

		app.MapGroup("/api/evaluations")
			.WithTags("Evaluations")
			.MapGet("/by-order/{orderId:guid}", GetEvaluationByOrder);

		return app;
	}

	private static async Task<CreatedAtRoute<CouponCreatedResponse>> CreateCoupon(
		CreateCouponRequest request,
		ICommandHandler<CreateCouponCommand, Guid> handler,
		CancellationToken cancellationToken)
	{
		var couponId = await handler.Handle(
			new CreateCouponCommand(
				request.Code,
				request.Description,
				request.DiscountType,
				request.Value,
				request.Currency,
				request.StartsOn?.UtcDateTime,
				request.EndsOn?.UtcDateTime,
				request.MinimumOrderAmount,
				request.MaxRedemptions,
				request.MaxRedemptionsPerCustomer),
			cancellationToken);

		return TypedResults.CreatedAtRoute(
			new CouponCreatedResponse(couponId),
			GetCouponRouteName,
			new { couponId });
	}

	private static async Task<Ok<PagedResult<CouponDto>>> ListCoupons(
		bool? isActive,
		int? page,
		int? pageSize,
		IDiscountQueries queries,
		CancellationToken cancellationToken)
	{
		var result = await queries.ListCouponsAsync(
			isActive,
			new PageRequest(
				page ?? 1,
				pageSize ?? PageRequest.DefaultPageSize),
			cancellationToken);

		return TypedResults.Ok(result);
	}

	private static async Task<Results<Ok<CouponDto>, NotFound>> GetCoupon(
		Guid couponId,
		IDiscountQueries queries,
		CancellationToken cancellationToken)
	{
		var coupon = await queries.GetCouponAsync(
			couponId,
			cancellationToken);

		return coupon is null
			? TypedResults.NotFound()
			: TypedResults.Ok(coupon);
	}

	private static async Task<NoContent> ActivateCoupon(
		Guid couponId,
		ICommandHandler<ActivateCouponCommand> handler,
		CancellationToken cancellationToken)
	{
		await handler.Handle(
			new ActivateCouponCommand(couponId),
			cancellationToken);

		return TypedResults.NoContent();
	}

	private static async Task<NoContent> DeactivateCoupon(
		Guid couponId,
		ICommandHandler<DeactivateCouponCommand> handler,
		CancellationToken cancellationToken)
	{
		await handler.Handle(
			new DeactivateCouponCommand(couponId),
			cancellationToken);

		return TypedResults.NoContent();
	}

	private static async Task<CreatedAtRoute<PromotionCreatedResponse>> CreatePromotion(
		CreatePromotionRequest request,
		ICommandHandler<CreatePromotionCommand, Guid> handler,
		CancellationToken cancellationToken)
	{
		var promotionId = await handler.Handle(
			new CreatePromotionCommand(
				request.Name,
				request.DiscountType,
				request.Value,
				request.Currency,
				request.StartsOn?.UtcDateTime,
				request.EndsOn?.UtcDateTime,
				request.MinimumOrderAmount),
			cancellationToken);

		return TypedResults.CreatedAtRoute(
			new PromotionCreatedResponse(promotionId),
			GetPromotionRouteName,
			new { promotionId });
	}

	private static async Task<Ok<PagedResult<PromotionDto>>> ListPromotions(
		bool? isActive,
		int? page,
		int? pageSize,
		IDiscountQueries queries,
		CancellationToken cancellationToken)
	{
		var result = await queries.ListPromotionsAsync(
			isActive,
			new PageRequest(
				page ?? 1,
				pageSize ?? PageRequest.DefaultPageSize),
			cancellationToken);

		return TypedResults.Ok(result);
	}

	private static async Task<Results<Ok<PromotionDto>, NotFound>> GetPromotion(
		Guid promotionId,
		IDiscountQueries queries,
		CancellationToken cancellationToken)
	{
		var promotion = await queries.GetPromotionAsync(
			promotionId,
			cancellationToken);

		return promotion is null
			? TypedResults.NotFound()
			: TypedResults.Ok(promotion);
	}

	private static async Task<NoContent> ActivatePromotion(
		Guid promotionId,
		ICommandHandler<ActivatePromotionCommand> handler,
		CancellationToken cancellationToken)
	{
		await handler.Handle(
			new ActivatePromotionCommand(promotionId),
			cancellationToken);

		return TypedResults.NoContent();
	}

	private static async Task<NoContent> DeactivatePromotion(
		Guid promotionId,
		ICommandHandler<DeactivatePromotionCommand> handler,
		CancellationToken cancellationToken)
	{
		await handler.Handle(
			new DeactivatePromotionCommand(promotionId),
			cancellationToken);

		return TypedResults.NoContent();
	}

	private static async Task<Results<Ok<DiscountEvaluationDto>, NotFound>> GetEvaluationByOrder(
		Guid orderId,
		IDiscountQueries queries,
		CancellationToken cancellationToken)
	{
		var evaluation = await queries.GetEvaluationByOrderAsync(
			orderId,
			cancellationToken);

		return evaluation is null
			? TypedResults.NotFound()
			: TypedResults.Ok(evaluation);
	}
}
