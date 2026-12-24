using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using System.Diagnostics;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace BuildingBlocks.Persistence.Tests;

public sealed class DatabaseHealthCheckTests : IDisposable
{
	private readonly TestDatabase _database = new();

	[Fact]
	public async Task ReachableDatabase_ShouldBeHealthy()
	{
		await using var context = _database.CreateContext();
		var options = (DbContextOptions<TestDbContext>)context.GetService<IDbContextOptions>();

		var result = await new DatabaseHealthCheck<TestDbContext>(options).CheckHealthAsync(new HealthCheckContext());

		Assert.Equal(HealthStatus.Healthy, result.Status);
	}

	[Fact]
	public async Task DatabaseThatNeverAnswers_ShouldBeUnhealthyAtTheDeadline()
	{
		// Like a frozen server: the probe hangs and ignores cancellation, as the driver does when even its
		// cancel request gets no reply.
		var check = new DatabaseHealthCheck<TestDbContext>(
			_ => Task.Delay(TimeSpan.FromSeconds(10), CancellationToken.None).ContinueWith(_ => true),
			TimeSpan.FromMilliseconds(300));
		var stopwatch = Stopwatch.StartNew();

		var result = await check.CheckHealthAsync(new HealthCheckContext());

		Assert.Equal(HealthStatus.Unhealthy, result.Status);
		Assert.Contains("did not answer", result.Description);
		Assert.True(stopwatch.Elapsed < TimeSpan.FromSeconds(3), $"The check took {stopwatch.Elapsed}.");
	}

	[Fact]
	public async Task ProbeThatBlocksBeforeReturningATask_ShouldStillMeetTheDeadline()
	{
		// What a real driver did against a frozen PostgreSQL: it blocked the calling thread.
		var check = new DatabaseHealthCheck<TestDbContext>(
			_ =>
			{
				Thread.Sleep(TimeSpan.FromSeconds(5));
				return Task.FromResult(true);
			},
			TimeSpan.FromMilliseconds(300));
		var stopwatch = Stopwatch.StartNew();

		var result = await check.CheckHealthAsync(new HealthCheckContext());

		Assert.Equal(HealthStatus.Unhealthy, result.Status);
		Assert.True(stopwatch.Elapsed < TimeSpan.FromSeconds(3), $"The check took {stopwatch.Elapsed}.");
	}

	[Fact]
	public async Task FailingProbe_ShouldBeUnhealthyWithTheError()
	{
		var check = new DatabaseHealthCheck<TestDbContext>(
			_ => Task.FromException<bool>(new InvalidOperationException("connection refused")),
			TimeSpan.FromSeconds(5));

		var result = await check.CheckHealthAsync(new HealthCheckContext());

		Assert.Equal(HealthStatus.Unhealthy, result.Status);
		Assert.Equal("connection refused", result.Exception?.Message);
	}

	public void Dispose()
	{
		_database.Dispose();
	}
}
