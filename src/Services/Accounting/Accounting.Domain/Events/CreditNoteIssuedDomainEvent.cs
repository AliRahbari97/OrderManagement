using BuildingBlocks.Domain;

namespace Accounting.Domain.Events;

public sealed record CreditNoteIssuedDomainEvent(
	Guid CreditNoteId,
	string CreditNoteNumber,
	Guid InvoiceId,
	Guid OrderId) : IDomainEvent;
