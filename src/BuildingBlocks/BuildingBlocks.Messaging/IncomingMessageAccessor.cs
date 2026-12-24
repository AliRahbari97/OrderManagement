namespace BuildingBlocks.Messaging;

/// <summary>
/// The message being handled in the current scope, set by the consumer before it calls the handler.
/// Lets code further down, such as the inbox, know which message a transaction belongs to.
/// </summary>
public sealed class IncomingMessageAccessor
{
	public IncomingMessageContext? Current { get; set; }
}
