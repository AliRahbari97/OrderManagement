using System.Diagnostics;

namespace BuildingBlocks.Messaging;

/// <summary>
/// Spans for publishing and consuming messages. The W3C trace context of the code that raised an event
/// travels with the message (through the outbox and an AMQP header), so one order can be followed as one
/// trace across every service.
/// </summary>
public static class MessagingTelemetry
{
	public const string SourceName = "OrderManagement.Messaging";

	/// <summary>The AMQP header that carries the W3C trace context.</summary>
	public const string TraceParentHeader = "traceparent";

	public static readonly ActivitySource Source = new(SourceName);

	/// <summary>The current trace context in W3C <c>traceparent</c> form, or <c>null</c> outside a trace.</summary>
	public static string? CurrentTraceParent()
	{
		var activity = Activity.Current;

		return activity is { IdFormat: ActivityIdFormat.W3C } ? activity.Id : null;
	}

	public static ActivityContext ParentFrom(string? traceParent)
	{
		return ActivityContext.TryParse(traceParent, traceState: null, isRemote: true, out var context)
			? context
			: default;
	}
}
