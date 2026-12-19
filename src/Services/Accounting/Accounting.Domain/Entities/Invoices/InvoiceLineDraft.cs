using BuildingBlocks.Domain;

namespace Accounting.Domain.Entities.Invoices;

public sealed record InvoiceLineDraft(
	Guid ProductId,
	Money UnitPrice,
	int Quantity);
