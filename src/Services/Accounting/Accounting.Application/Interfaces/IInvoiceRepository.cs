using Accounting.Domain.Entities.Invoices;

namespace Accounting.Application.Interfaces;

public interface IInvoiceRepository
{
	Task<bool> ExistsForOrderAsync(
		Guid orderId,
		CancellationToken cancellationToken = default);

	/// <summary>Loads the invoice of an order with its lines, to change it.</summary>
	Task<Invoice?> GetByOrderAsync(
		Guid orderId,
		CancellationToken cancellationToken = default);

	Task AddAsync(
		Invoice invoice,
		CancellationToken cancellationToken = default);
}
