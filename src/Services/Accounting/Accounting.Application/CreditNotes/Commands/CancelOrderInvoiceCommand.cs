namespace Accounting.Application.CreditNotes.Commands;

public sealed record CancelOrderInvoiceCommand(
	Guid OrderId,
	Guid CustomerId);
