using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace BuildingBlocks.ServiceDefaults;

/// <summary>Writes a health report as JSON with the result of every check, so a failure says what failed.</summary>
internal static class HealthReportWriter
{
	private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

	public static Task WriteAsync(
		HttpContext context,
		HealthReport report)
	{
		context.Response.ContentType = "application/json";

		var body = new
		{
			Status = report.Status.ToString(),
			DurationMs = Math.Round(report.TotalDuration.TotalMilliseconds, 1),
			Checks = report.Entries.ToDictionary(
				entry => entry.Key,
				entry => new
				{
					Status = entry.Value.Status.ToString(),
					DurationMs = Math.Round(entry.Value.Duration.TotalMilliseconds, 1),
					Error = entry.Value.Exception?.Message ?? entry.Value.Description
				})
		};

		return context.Response.WriteAsync(
			JsonSerializer.Serialize(body, Options),
			context.RequestAborted);
	}
}
