using BuildingBlocks.Application.Exceptions;
using BuildingBlocks.Domain;
using Microsoft.AspNetCore.Diagnostics;
using Ordering.Application.Exceptions;

namespace Ordering.API.ErrorHandling;

internal sealed class OrderingExceptionHandler : IExceptionHandler
{
	private readonly IProblemDetailsService _problemDetailsService;

	public OrderingExceptionHandler(IProblemDetailsService problemDetailsService)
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
			OrderNotFoundException => (StatusCodes.Status404NotFound, "Order not found"),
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
