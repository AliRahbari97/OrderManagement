using BuildingBlocks.Application.Exceptions;
using BuildingBlocks.Domain;
using Discount.Application.Exceptions;
using Microsoft.AspNetCore.Diagnostics;

namespace Discount.API.ErrorHandling;

internal sealed class DiscountExceptionHandler : IExceptionHandler
{
	private readonly IProblemDetailsService _problemDetailsService;

	public DiscountExceptionHandler(IProblemDetailsService problemDetailsService)
	{
		_problemDetailsService = problemDetailsService;
	}

	public async ValueTask<bool> TryHandleAsync(
		HttpContext httpContext,
		Exception exception,
		CancellationToken cancellationToken)
	{
		var (statusCode, title) = exception switch
		{
			BadHttpRequestException badRequest => (badRequest.StatusCode, "Invalid request"),
			CouponNotFoundException => (StatusCodes.Status404NotFound, "Coupon not found"),
			PromotionNotFoundException => (StatusCodes.Status404NotFound, "Promotion not found"),
			CouponCodeAlreadyExistsException => (StatusCodes.Status409Conflict, "Coupon code already exists"),
			ConcurrencyConflictException => (StatusCodes.Status409Conflict, "Concurrency conflict"),
			DomainException => (StatusCodes.Status422UnprocessableEntity, "Business rule violated"),
			ArgumentException => (StatusCodes.Status400BadRequest, "Invalid request"),
			_ => (0, string.Empty)
		};

		if (statusCode == 0)
			return false;

		httpContext.Response.StatusCode = statusCode;

		return await _problemDetailsService.TryWriteAsync(new ProblemDetailsContext
		{
			HttpContext = httpContext,
			Exception = exception,
			ProblemDetails =
			{
				Status = statusCode,
				Title = title,
				Detail = exception.Message
			}
		});
	}
}
