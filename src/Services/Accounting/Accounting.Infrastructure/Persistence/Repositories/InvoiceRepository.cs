using Accounting.Application.Interfaces;
using Accounting.Domain.Entities.Invoices;
using Microsoft.EntityFrameworkCore;

namespace Accounting.Infrastructure.Persistence.Repositories;

internal sealed class InvoiceRepository : IInvoiceRepository
{
	private readonly AccountingDbContext _dbContext;

	public InvoiceRepository(AccountingDbContext dbContext)
	{
		_dbContext = dbContext;
	}

	public Task<bool> ExistsForOrderAsync(
		Guid orderId,
		CancellationToken cancellationToken = default)
	{
		return _dbContext.Invoices.AnyAsync(
			invoice => invoice.OrderId == orderId,
			cancellationToken);
	}

	public Task<Invoice?> GetByOrderAsync(
		Guid orderId,
		CancellationToken cancellationToken = default)
	{
		return _dbContext.Invoices
			.Include(invoice => invoice.Lines)
			.SingleOrDefaultAsync(
				invoice => invoice.OrderId == orderId,
				cancellationToken);
	}

	public async Task AddAsync(
		Invoice invoice,
		CancellationToken cancellationToken = default)
	{
		await _dbContext.Invoices.AddAsync(
			invoice,
			cancellationToken);
	}
}
