namespace BuildingBlocks.Messaging.RabbitMq;

public sealed class RabbitMqOptions
{
	public const string SectionName = "RabbitMq";

	public string HostName { get; set; } = "localhost";

	public int Port { get; set; } = 5672;

	public string UserName { get; set; } = "guest";

	public string Password { get; set; } = "guest";

	public string VirtualHost { get; set; } = "/";

	public string ClientName { get; set; } = "ordermanagement";

	public string Exchange { get; set; } = "ordermanagement.events";

	public string DeadLetterExchange { get; set; } = "ordermanagement.dead-letter";

	/// <summary>
	/// How long to wait before each retry of a failed message. Leave unset for the defaults
	/// (5 seconds, 30 seconds, 2 minutes); an empty list dead-letters a failed message at once.
	/// </summary>
	public TimeSpan[]? RetryDelays { get; set; }

	public static IReadOnlyList<TimeSpan> DefaultRetryDelays { get; } =
		[TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(30), TimeSpan.FromMinutes(2)];

	public IReadOnlyList<TimeSpan> EffectiveRetryDelays =>
		RetryDelays ?? DefaultRetryDelays;
}
