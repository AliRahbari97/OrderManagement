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
}
