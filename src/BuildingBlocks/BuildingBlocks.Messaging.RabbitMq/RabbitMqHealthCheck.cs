using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace BuildingBlocks.Messaging.RabbitMq;

/// <summary>Ready when the shared connection to RabbitMQ is open (opening it if needed).</summary>
internal sealed class RabbitMqHealthCheck : IHealthCheck
{
	private readonly RabbitMqConnectionProvider _connectionProvider;

	public RabbitMqHealthCheck(RabbitMqConnectionProvider connectionProvider)
	{
		_connectionProvider = connectionProvider;
	}

	public async Task<HealthCheckResult> CheckHealthAsync(
		HealthCheckContext context,
		CancellationToken cancellationToken = default)
	{
		try
		{
			var connection = await _connectionProvider.GetConnectionAsync(cancellationToken);

			return connection.IsOpen
				? HealthCheckResult.Healthy()
				: HealthCheckResult.Unhealthy("The RabbitMQ connection is closed.");
		}
		catch (Exception exception)
		{
			return HealthCheckResult.Unhealthy("RabbitMQ is not reachable.", exception);
		}
	}
}
