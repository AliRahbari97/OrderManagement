namespace Accounting.Application.Invoices.Commands;

public sealed record IssueInvoiceCommand(
	Guid OrderId,
	Guid CustomerId,
	string Currency,
	IReadOnlyList<IssueInvoiceLine> Lines,
	decimal Discount,
	decimal ExpectedTotal);

public sealed record IssueInvoiceLine(
	Guid ProductId,
	decimal UnitPrice,
	int Quantity);
