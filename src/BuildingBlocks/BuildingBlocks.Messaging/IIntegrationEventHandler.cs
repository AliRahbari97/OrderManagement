using BuildingBlocks.Contracts;

namespace BuildingBlocks.Messaging;

public interface IIntegrationEventHandler<in TEvent>
	where TEvent : IIntegrationEvent
{
	Task HandleAsync(
		TEvent integrationEvent,
		IncomingMessageContext context,
		CancellationToken cancellationToken = default);
}
