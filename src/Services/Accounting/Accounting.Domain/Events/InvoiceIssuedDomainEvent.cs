using BuildingBlocks.Domain;

namespace Accounting.Domain.Events;

public sealed record InvoiceIssuedDomainEvent(
	Guid InvoiceId,
	string InvoiceNumber,
	Guid OrderId) : IDomainEvent;
