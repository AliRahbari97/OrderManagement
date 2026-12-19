namespace BuildingBlocks.Application.Exceptions;

public sealed class ConcurrencyConflictException : Exception
{
	public ConcurrencyConflictException(Exception innerException)
		: base("The resource was changed by another request. Reload it and try again.", innerException)
	{
	}
}
