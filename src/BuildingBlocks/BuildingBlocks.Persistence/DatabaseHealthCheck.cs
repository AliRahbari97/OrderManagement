using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace BuildingBlocks.Persistence;

/// <summary>
/// Ready when the database answers within <see cref="DefaultTimeout"/>. The check stops waiting at the deadline
/// instead of relying on cancellation: against a database that accepts connections but never replies, the
/// driver's own cancellation needs a reply too, and the probe would hang. Three things a live test against a
/// frozen PostgreSQL showed are all needed: the deadline, starting the probe on the thread pool, and a context
/// the probe owns.
/// </summary>
internal sealed class DatabaseHealthCheck<TDbContext> : IHealthCheck
	where TDbContext : DbContext
{
	public static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(5);

	private readonly Func<CancellationToken, Task<bool>> _probe;
	private readonly TimeSpan _timeout;

	public DatabaseHealthCheck(DbContextOptions<TDbContext> options)
		: this(cancellationToken => CanConnectAsync(options, cancellationToken), DefaultTimeout)
	{
	}

	internal DatabaseHealthCheck(
		Func<CancellationToken, Task<bool>> probe,
		TimeSpan timeout)
	{
		_probe = probe;
		_timeout = timeout;
	}

	/// <summary>
	/// Uses a context of its own, not the one of the check's scope: closing a connection to a database that
	/// does not answer blocks too, and the scope's context is disposed as soon as the check returns.
	/// </summary>
	private static async Task<bool> CanConnectAsync(
		DbContextOptions<TDbContext> options,
		CancellationToken cancellationToken)
	{
		await using var context = (TDbContext)Activator.CreateInstance(typeof(TDbContext), options)!;

		return await context.Database.CanConnectAsync(cancellationToken);
	}

	public async Task<HealthCheckResult> CheckHealthAsync(
		HealthCheckContext context,
		CancellationToken cancellationToken = default)
	{
		using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
		deadline.CancelAfter(_timeout);

		// Started on the thread pool: a driver can block before it returns its task, and then the deadline
		// below would never be reached.
		var probe = Task.Run(() => _probe(deadline.Token), CancellationToken.None);

		// A probe left behind still finishes or fails on its own; observe it so its error is not unobserved.
		_ = probe.ContinueWith(
			task => task.Exception,
			CancellationToken.None,
			TaskContinuationOptions.OnlyOnFaulted,
			TaskScheduler.Default);

		var finished = await Task.WhenAny(probe, Task.Delay(_timeout, cancellationToken));

		if (finished != probe)
			return HealthCheckResult.Unhealthy($"The database did not answer within {_timeout.TotalSeconds:0.#} seconds.");

		try
		{
			return await probe
				? HealthCheckResult.Healthy()
				: HealthCheckResult.Unhealthy("Cannot connect to the database.");
		}
		catch (Exception exception)
		{
			return HealthCheckResult.Unhealthy("Cannot connect to the database.", exception);
		}
	}
}
