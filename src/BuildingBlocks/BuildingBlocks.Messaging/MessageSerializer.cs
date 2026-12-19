using System.Text.Json;

namespace BuildingBlocks.Messaging;

public static class MessageSerializer
{
	private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

	public static string Serialize<TMessage>(TMessage message)
	{
		return JsonSerializer.Serialize(message, Options);
	}

	public static TMessage Deserialize<TMessage>(ReadOnlySpan<byte> utf8Json)
	{
		return JsonSerializer.Deserialize<TMessage>(utf8Json, Options)
			?? throw new JsonException($"Message body could not be read as {typeof(TMessage).Name}.");
	}
}
