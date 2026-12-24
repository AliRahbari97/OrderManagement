namespace Accounting.Infrastructure.Persistence;

/// <summary>The last number handed out for one series (for example INV or CN) in one year.</summary>
internal sealed class DocumentNumberCounter
{
	public string Series { get; private set; } = null!;

	public int Year { get; private set; }

	public long LastNumber { get; private set; }
}
