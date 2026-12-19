namespace BuildingBlocks.Contracts;

public interface IIntegrationEvent
{
	static abstract string EventName { get; }
}
