namespace BuildingBlocks.Messaging;

public interface IEventBus
{
	Task PublishAsync(
		OutgoingMessage message,
		CancellationToken cancellationToken = default);
}
