using System.Text;
using System.Text.Json;
using BuildingBlocks.Messaging.RabbitMq;

namespace BuildingBlocks.Messaging.Tests;

public class RetryPolicyTests
{
	private static readonly RetryPolicy Policy = new(
		[TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(30), TimeSpan.FromMinutes(2)]);

	[Theory]
	[InlineData(1, 5)]
	[InlineData(2, 30)]
	[InlineData(3, 120)]
	public void FailedAttempt_ShouldWaitTheMatchingDelay(int failedAttempt, int expectedSeconds)
	{
		Assert.Equal(
			TimeSpan.FromSeconds(expectedSeconds),
			Policy.NextDelay(new InvalidOperationException("database unavailable"), failedAttempt));
	}

	[Fact]
	public void AfterTheLastDelay_ShouldDeadLetter()
	{
		Assert.Null(Policy.NextDelay(new InvalidOperationException(), failedAttempt: 4));
	}

	[Fact]
	public void UnreadableMessage_ShouldDeadLetterAtOnce()
	{
		Assert.Null(Policy.NextDelay(new JsonException("bad body"), failedAttempt: 1));
	}

	[Fact]
	public void WithoutDelays_ShouldDeadLetterAtOnce()
	{
		Assert.Null(new RetryPolicy([]).NextDelay(new InvalidOperationException(), 1));
	}

	[Fact]
	public void NonPositiveDelay_ShouldBeRejected()
	{
		Assert.Throws<ArgumentException>(() => new RetryPolicy([TimeSpan.Zero]));
	}

	[Theory]
	[InlineData(5_000, "accounting.order-confirmed.retry.5s")]
	[InlineData(120_000, "accounting.order-confirmed.retry.2m")]
	[InlineData(3_600_000, "accounting.order-confirmed.retry.1h")]
	[InlineData(1_500, "accounting.order-confirmed.retry.1500ms")]
	public void RetryQueueName_ShouldNameTheDelay(int milliseconds, string expected)
	{
		Assert.Equal(
			expected,
			RetryPolicy.RetryQueueName("accounting.order-confirmed", TimeSpan.FromMilliseconds(milliseconds)));
	}

	[Fact]
	public void ReadAttempt_ShouldDefaultToTheFirstAttempt()
	{
		Assert.Equal(1, RetryPolicy.ReadAttempt(null));
		Assert.Equal(1, RetryPolicy.ReadAttempt(new Dictionary<string, object?>()));
	}

	[Fact]
	public void ReadAttempt_ShouldReadTheHeaderInTheFormsTheClientDelivers()
	{
		Assert.Equal(3, RetryPolicy.ReadAttempt(new Dictionary<string, object?> { [RetryPolicy.AttemptHeader] = 3 }));
		Assert.Equal(3, RetryPolicy.ReadAttempt(new Dictionary<string, object?> { [RetryPolicy.AttemptHeader] = 3L }));
		Assert.Equal(3, RetryPolicy.ReadAttempt(new Dictionary<string, object?> { [RetryPolicy.AttemptHeader] = Encoding.UTF8.GetBytes("3") }));
	}

	[Theory]
	[InlineData("x-death", true)]
	[InlineData("x-first-death-reason", true)]
	[InlineData("x-last-death-queue", true)]
	[InlineData("x-attempt", false)]
	[InlineData("traceparent", false)]
	public void BrokerManagedHeaders_ShouldNotBeCopied(string header, bool brokerManaged)
	{
		Assert.Equal(brokerManaged, RabbitMqHeaders.IsBrokerManaged(header));
	}

	[Fact]
	public void Options_WithoutConfiguredDelays_ShouldUseTheDefaults()
	{
		Assert.Equal(RabbitMqOptions.DefaultRetryDelays, new RabbitMqOptions().EffectiveRetryDelays);
		Assert.Empty(new RabbitMqOptions { RetryDelays = [] }.EffectiveRetryDelays);
	}
}
