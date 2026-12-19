using Microsoft.AspNetCore.Diagnostics;

namespace Accounting.API.ErrorHandling;

internal sealed class AccountingExceptionHandler : IExceptionHandler
{
	private readonly IProblemDetailsService _problemDetailsService;

	public AccountingExceptionHandler(IProblemDetailsService problemDetailsService)
	{
		_problemDetailsService = problemDetailsService;
	}

	public async ValueTask<bool> TryHandleAsync(
		HttpContext httpContext,
		Exception exception,
		CancellationToken cancellationToken)
	{
		var statusCode = exception switch
		{
			BadHttpRequestException badRequest => badRequest.StatusCode,
			ArgumentException => StatusCodes.Status400BadRequest,
			_ => 0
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
				Title = "Invalid request",
				Detail = exception.Message
			}
		});
	}
}
