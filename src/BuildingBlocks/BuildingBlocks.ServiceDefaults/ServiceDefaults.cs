using BuildingBlocks.Messaging;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Npgsql;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace BuildingBlocks.ServiceDefaults;

/// <summary>
/// What every service host needs, set up the same way: distributed tracing, health checks, and the
/// endpoints that expose them.
/// </summary>
public static class ServiceDefaults
{
	public const string LiveTag = "live";

	/// <summary>Where traces are sent, for example <c>http://localhost:4317</c>. No traces are exported without it.</summary>
	public const string OtlpEndpointSetting = "OTEL_EXPORTER_OTLP_ENDPOINT";

	/// <param name="serviceName">The name the service has in traces, for example <c>ordering</c>.</param>
	public static IHostApplicationBuilder AddServiceDefaults(
		this IHostApplicationBuilder builder,
		string serviceName)
	{
		builder.AddTracing(serviceName);

		builder.Services.AddHealthChecks()
			.AddCheck("self", () => HealthCheckResult.Healthy(), tags: [LiveTag]);

		return builder;
	}

	/// <summary>
	/// One trace follows an order through every service: the HTTP request, the database commands, the
	/// outbox publish and each consumer that handles the event. Log entries carry the trace and span ids.
	/// </summary>
	private static void AddTracing(
		this IHostApplicationBuilder builder,
		string serviceName)
	{
		builder.Logging.Configure(options => options.ActivityTrackingOptions =
			ActivityTrackingOptions.TraceId | ActivityTrackingOptions.SpanId | ActivityTrackingOptions.ParentId);

		var exportTraces = !string.IsNullOrWhiteSpace(builder.Configuration[OtlpEndpointSetting]);

		builder.Services.AddOpenTelemetry()
			.ConfigureResource(resource => resource.AddService(serviceName))
			.WithTracing(tracing =>
			{
				tracing
					.AddAspNetCoreInstrumentation(options => options.Filter = IsTraced)
					.AddNpgsql()
					.AddSource(MessagingTelemetry.SourceName);

				if (exportTraces)
					tracing.AddOtlpExporter();
			});
	}

	/// <summary>Health probes, the API reference and the OpenAPI document would only add noise.</summary>
	private static bool IsTraced(HttpContext context)
	{
		var path = context.Request.Path;

		return !path.StartsWithSegments("/health")
			&& !path.StartsWithSegments("/scalar")
			&& !path.StartsWithSegments("/openapi");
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
