using BuildingBlocks.Messaging;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;

namespace BuildingBlocks.ServiceDefaults;

/// <summary>
/// Admin endpoints for the messages this service's consumers gave up on. They are off unless
/// <see cref="EnabledSetting"/> is true, because the system has no authentication yet.
/// </summary>
public static class DeadLetterEndpoints
{
	public const string EnabledSetting = "DeadLetters:AdminEndpoints";

	private const int DefaultPeekLimit = 10;
	private const int DefaultReplayLimit = 100;

	public static IEndpointRouteBuilder MapDeadLetterEndpoints(this IEndpointRouteBuilder app)
	{
		var deadLetters = app.MapGroup("/admin/dead-letters")
			.WithTags("Dead letters");

		deadLetters.MapGet("/", List);
		deadLetters.MapGet("/{queueName}", Peek);
		deadLetters.MapPost("/{queueName}/replay", Replay);

		return app;
	}

	private static async Task<Ok<IReadOnlyList<DeadLetterQueueInfo>>> List(
		IDeadLetterQueues deadLetters,
		CancellationToken cancellationToken)
	{
		return TypedResults.Ok(await deadLetters.ListAsync(cancellationToken));
	}

	private static async Task<Results<Ok<IReadOnlyList<DeadLetteredMessage>>, ProblemHttpResult>> Peek(
		string queueName,
		int? limit,
		IDeadLetterQueues deadLetters,
		CancellationToken cancellationToken)
	{
		try
		{
			return TypedResults.Ok(await deadLetters.PeekAsync(
				queueName,
				limit ?? DefaultPeekLimit,
				cancellationToken));
		}
		catch (UnknownQueueException exception)
		{
			return NotFound(exception);
		}
	}

	private static async Task<Results<Ok<ReplayResult>, ProblemHttpResult>> Replay(
		string queueName,
		int? limit,
		IDeadLetterQueues deadLetters,
		CancellationToken cancellationToken)
	{
		try
		{
			var replayed = await deadLetters.ReplayAsync(
				queueName,
				limit ?? DefaultReplayLimit,
				cancellationToken);

			return TypedResults.Ok(new ReplayResult(queueName, replayed));
		}
		catch (UnknownQueueException exception)
		{
			return NotFound(exception);
		}
	}

	private static ProblemHttpResult NotFound(Exception exception)
	{
		return TypedResults.Problem(
			exception.Message,
			statusCode: StatusCodes.Status404NotFound,
			title: "Queue not found");
	}

	public sealed record ReplayResult(
		string QueueName,
		int Replayed);
}
