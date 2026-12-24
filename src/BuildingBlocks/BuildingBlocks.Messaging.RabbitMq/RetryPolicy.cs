using System.Text;
using System.Text.Json;

namespace BuildingBlocks.Messaging.RabbitMq;

/// <summary>
/// Decides what happens to a message whose handler failed: try it again later, or give up and move it to the
/// dead-letter queue. Attempt <c>n</c> waits <c>RetryDelays[n - 1]</c>; after the last delay the message is
/// dead-lettered. A message that cannot be read is dead-lettered at once, because no retry can fix it.
/// </summary>
internal sealed class RetryPolicy
{
	public const string AttemptHeader = "x-attempt";

	private readonly IReadOnlyList<TimeSpan> _delays;

	public RetryPolicy(IReadOnlyList<TimeSpan> delays)
	{
		if (delays.Any(delay => delay <= TimeSpan.Zero))
			throw new ArgumentException(
				"Retry delays must be positive.",
				nameof(delays));

		_delays = delays;
	}

	public IReadOnlyList<TimeSpan> Delays => _delays;

	/// <summary>The delay before the next attempt, or <c>null</c> when the message goes to the dead-letter queue.</summary>
	public TimeSpan? NextDelay(
		Exception exception,
		int failedAttempt)
	{
		if (IsPermanent(exception))
			return null;

		return failedAttempt >= 1 && failedAttempt <= _delays.Count
			? _delays[failedAttempt - 1]
			: null;
	}

	public static bool IsPermanent(Exception exception)
	{
		return exception is JsonException or NotSupportedException;
	}

	/// <summary>The queue a message waits in before going back to <paramref name="queueName"/>.</summary>
	public static string RetryQueueName(
		string queueName,
		TimeSpan delay)
	{
		return $"{queueName}.retry.{Label(delay)}";
	}

	/// <summary>The attempt this delivery is: 1 for the first, 2 for the first retry, and so on.</summary>
	public static int ReadAttempt(IDictionary<string, object?>? headers)
	{
		if (headers is null || !headers.TryGetValue(AttemptHeader, out var value) || value is null)
			return 1;

		var attempt = value switch
		{
			int number => number,
			long number => (int)number,
			byte[] bytes when int.TryParse(Encoding.UTF8.GetString(bytes), out var parsed) => parsed,
			string text when int.TryParse(text, out var parsed) => parsed,
			_ => 1
		};

		return Math.Max(attempt, 1);
	}

	private static string Label(TimeSpan delay)
	{
		if (delay.TotalHours >= 1 && delay.TotalHours == Math.Floor(delay.TotalHours))
			return $"{delay.TotalHours:0}h";

		if (delay.TotalMinutes >= 1 && delay.TotalMinutes == Math.Floor(delay.TotalMinutes))
			return $"{delay.TotalMinutes:0}m";

		if (delay.TotalSeconds >= 1 && delay.TotalSeconds == Math.Floor(delay.TotalSeconds))
			return $"{delay.TotalSeconds:0}s";

		return $"{delay.TotalMilliseconds:0}ms";
	}
}
