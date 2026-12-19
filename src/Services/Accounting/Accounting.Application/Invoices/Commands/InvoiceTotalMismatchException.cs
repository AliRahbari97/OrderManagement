namespace Accounting.Application.Invoices.Commands;

public sealed class InvoiceTotalMismatchException : Exception
{
	public InvoiceTotalMismatchException(
		Guid orderId,
		decimal expectedTotal,
		decimal calculatedTotal)
		: base($"Order '{orderId}' reported a total of {expectedTotal} but its lines add up to {calculatedTotal}.")
	{
	}
}
