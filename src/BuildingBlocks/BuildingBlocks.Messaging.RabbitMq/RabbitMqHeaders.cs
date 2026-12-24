namespace BuildingBlocks.Messaging.RabbitMq;

internal static class RabbitMqHeaders
{
	/// <summary>
	/// Headers RabbitMQ adds when it dead-letters a message. They describe that one hop, so they are not
	/// copied onto a message published again.
	/// </summary>
	public static bool IsBrokerManaged(string header)
	{
		return header is "x-death" or "x-delivery-count"
			|| header.StartsWith("x-first-death-", StringComparison.Ordinal)
			|| header.StartsWith("x-last-death-", StringComparison.Ordinal);
	}
}
