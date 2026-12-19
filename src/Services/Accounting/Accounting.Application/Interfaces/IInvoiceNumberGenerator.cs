using Accounting.Domain.ValueObjects;

namespace Accounting.Application.Interfaces;

public interface IInvoiceNumberGenerator
{
	Task<InvoiceNumber> NextAsync(
		int year,
		CancellationToken cancellationToken = default);
}
