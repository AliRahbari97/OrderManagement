namespace Accounting.Infrastructure.Persistence;

internal sealed class InvoiceNumberCounter
{
	public int Year { get; private set; }

	public long LastNumber { get; private set; }
}
