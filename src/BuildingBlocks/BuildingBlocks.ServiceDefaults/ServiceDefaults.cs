using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Hosting;

namespace BuildingBlocks.ServiceDefaults;

/// <summary>
/// What every service host needs, set up the same way: health checks, and the endpoints that expose them.
/// </summary>
public static class ServiceDefaults
{
	public const string LiveTag = "live";

	public static IHostApplicationBuilder AddServiceDefaults(this IHostApplicationBuilder builder)
	{
		builder.Services.AddHealthChecks()
			.AddCheck("self", () => HealthCheckResult.Healthy(), tags: [LiveTag]);

		return builder;
	}

	/// <summary>
	/// <c>/health/live</c> answers whether the process is running, so an orchestrator knows when to restart it.
	/// <c>/health/ready</c> runs every other registered check (the database, the broker) and answers whether
	/// the service can do its work, so traffic is only sent to it when it can.
	/// </summary>
	public static WebApplication MapServiceDefaults(this WebApplication app)
	{
		app.MapHealthChecks("/health/live", new HealthCheckOptions
		{
			Predicate = check => check.Tags.Contains(LiveTag),
			ResponseWriter = HealthReportWriter.WriteAsync
		});

		app.MapHealthChecks("/health/ready", new HealthCheckOptions
		{
			Predicate = check => !check.Tags.Contains(LiveTag),
			ResponseWriter = HealthReportWriter.WriteAsync
		});

		if (app.Configuration.GetValue<bool>(DeadLetterEndpoints.EnabledSetting))
			app.MapDeadLetterEndpoints();

		return app;
	}
}
