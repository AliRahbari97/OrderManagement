using BuildingBlocks.Application.Commands;
using BuildingBlocks.Application.Queries;
using Microsoft.AspNetCore.Http.HttpResults;
using Ordering.Application.Orders.Commands;
using Ordering.Application.Orders.Queries;
using Ordering.Domain.Enums;

namespace Ordering.API.Endpoints;

public static class OrderEndpoints
{
	private const string GetOrderRouteName = "GetOrder";
	private const int DefaultPageSize = 20;

	public static IEndpointRouteBuilder MapOrderEndpoints(this IEndpointRouteBuilder app)
	{
		var orders = app.MapGroup("/api/orders")
			.WithTags("Orders");

		orders.MapPost("/", CreateOrder);
		orders.MapGet("/", ListOrders);
		orders.MapGet("/{orderId:guid}", GetOrder).WithName(GetOrderRouteName);
		orders.MapPost("/{orderId:guid}/items", AddItem);
		orders.MapDelete("/{orderId:guid}/items/{productId:guid}", RemoveItem);
		orders.MapPost("/{orderId:guid}/place", PlaceOrder);
		orders.MapPost("/{orderId:guid}/cancel", CancelOrder);

		return app;
	}

	private static async Task<CreatedAtRoute<OrderCreatedResponse>> CreateOrder(
		CreateOrderRequest request,
		ICommandHandler<CreateOrderCommand, Guid> handler,
		CancellationToken cancellationToken)
	{
		var address = request.ShippingAddress
			?? throw new ArgumentException(
				"Shipping address is required.",
				nameof(request.ShippingAddress));

		var orderId = await handler.Handle(
			new CreateOrderCommand(
				request.CustomerId,
				request.Currency,
				address.Country,
				address.City,
				address.Street,
				address.PostalCode),
			cancellationToken);

		return TypedResults.CreatedAtRoute(
			new OrderCreatedResponse(orderId),
			GetOrderRouteName,
			new { orderId });
	}

	private static async Task<Ok<PagedResult<OrderSummaryDto>>> ListOrders(
		OrderStatus? status,
		Guid? customerId,
		int? page,
		int? pageSize,
		IOrderQueries queries,
		CancellationToken cancellationToken)
	{
		var filter = new OrderListFilter(
			status,
			customerId,
			page ?? 1,
			pageSize ?? DefaultPageSize);

		var result = await queries.ListAsync(
			filter,
			cancellationToken);

		return TypedResults.Ok(result);
	}

	private static async Task<Results<Ok<OrderDetailsDto>, NotFound>> GetOrder(
		Guid orderId,
		IOrderQueries queries,
		CancellationToken cancellationToken)
	{
		var order = await queries.GetByIdAsync(
			orderId,
			cancellationToken);

		return order is null
			? TypedResults.NotFound()
			: TypedResults.Ok(order);
	}

	private static async Task<NoContent> AddItem(
		Guid orderId,
		AddOrderItemRequest request,
		ICommandHandler<AddOrderItemCommand> handler,
		CancellationToken cancellationToken)
	{
		await handler.Handle(
			new AddOrderItemCommand(
				orderId,
				request.ProductId,
				request.UnitPrice,
				request.Currency,
				request.Quantity),
			cancellationToken);

		return TypedResults.NoContent();
	}

	private static async Task<NoContent> RemoveItem(
		Guid orderId,
		Guid productId,
		ICommandHandler<RemoveOrderItemCommand> handler,
		CancellationToken cancellationToken)
	{
		await handler.Handle(
			new RemoveOrderItemCommand(
				orderId,
				productId),
			cancellationToken);

		return TypedResults.NoContent();
	}

	private static async Task<AcceptedAtRoute> PlaceOrder(
		Guid orderId,
		PlaceOrderRequest? request,
		ICommandHandler<PlaceOrderCommand> handler,
		CancellationToken cancellationToken)
	{
		await handler.Handle(
			new PlaceOrderCommand(
				orderId,
				request?.CouponCode),
			cancellationToken);

		return TypedResults.AcceptedAtRoute(
			GetOrderRouteName,
			new { orderId });
	}

	private static async Task<NoContent> CancelOrder(
		Guid orderId,
		ICommandHandler<CancelOrderCommand> handler,
		CancellationToken cancellationToken)
	{
		await handler.Handle(
			new CancelOrderCommand(orderId),
			cancellationToken);

		return TypedResults.NoContent();
	}
}
