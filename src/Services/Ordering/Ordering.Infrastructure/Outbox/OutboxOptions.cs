namespace Ordering.Infrastructure.Outbox;

public sealed class OutboxOptions
{
	public const string SectionName = "Outbox";

	public TimeSpan PollingInterval { get; set; } = TimeSpan.FromSeconds(2);

	public int BatchSize { get; set; } = 20;
}
