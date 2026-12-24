using BuildingBlocks.Messaging;

namespace BuildingBlocks.Inbox;

/// <summary>A message one consumer has processed. The key is the message id and the consumer's queue.</summary>
public sealed class InboxMessage
{
	private InboxMessage()
	{
		MessageId = null!;
		Consumer = null!;
		EventName = null!;
	}

	public string MessageId { get; private set; }

	public string Consumer { get; private set; }

	public string EventName { get; private set; }

	public DateTime ProcessedOnUtc { get; private set; }

	public static InboxMessage From(
		IncomingMessageContext message,
		DateTime processedOnUtc)
	{
		return new InboxMessage
		{
			MessageId = message.MessageId,
			Consumer = message.QueueName,
			EventName = message.EventName,
			ProcessedOnUtc = processedOnUtc
		};
	}
}
