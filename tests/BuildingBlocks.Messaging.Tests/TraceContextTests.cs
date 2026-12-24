using System.Diagnostics;
using BuildingBlocks.Contracts.Ordering;

namespace BuildingBlocks.Messaging.Tests;

public sealed class TraceContextTests : IDisposable
{
	private static readonly ActivitySource TestSource = new("TraceContextTests");

	private readonly ActivityListener _listener = new()
	{
		ShouldListenTo = _ => true,
		Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded
	};

	public TraceContextTests()
	{
		ActivitySource.AddActivityListener(_listener);
	}

	[Fact]
	public void MessageCreatedInATrace_ShouldCarryItsTraceParent()
	{
		using var request = TestSource.StartActivity("POST /api/orders/{id}/place")!;

		var message = OutgoingMessage.Create(Cancelled(), DateTime.UtcNow);

		Assert.Equal(request.Id, message.TraceParent);
		Assert.Matches("^00-[0-9a-f]{32}-[0-9a-f]{16}-0[01]$", message.TraceParent);
	}

	[Fact]
	public void MessageCreatedOutsideATrace_ShouldCarryNone()
	{
		Assert.Null(Activity.Current);
		Assert.Null(OutgoingMessage.Create(Cancelled(), DateTime.UtcNow).TraceParent);
	}

	[Fact]
	public void ParentFrom_ShouldContinueTheSameTrace()
	{
		using var request = TestSource.StartActivity("request")!;
		var traceParent = request.Id;
		request.Stop();

		using var publish = MessagingTelemetry.Source.StartActivity(
			"publish",
			ActivityKind.Producer,
			MessagingTelemetry.ParentFrom(traceParent))!;

		Assert.Equal(request.TraceId, publish.TraceId);
		Assert.Equal(request.SpanId, publish.ParentSpanId);
	}

	[Theory]
	[InlineData(null)]
	[InlineData("")]
	[InlineData("not-a-trace-parent")]
	public void ParentFrom_WithoutAValidHeader_ShouldStartAFreshTrace(string? traceParent)
	{
		Assert.Equal(default, MessagingTelemetry.ParentFrom(traceParent));
	}

	public void Dispose()
	{
		_listener.Dispose();
	}

	private static OrderCancelledV1 Cancelled()
	{
		return new OrderCancelledV1(Guid.NewGuid(), Guid.NewGuid(), false);
	}
}
