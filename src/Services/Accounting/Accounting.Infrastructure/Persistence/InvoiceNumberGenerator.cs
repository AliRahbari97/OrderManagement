using Accounting.Application.Interfaces;
using Accounting.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;

namespace Accounting.Infrastructure.Persistence;

internal sealed class InvoiceNumberGenerator : IInvoiceNumberGenerator
{
	private readonly AccountingDbContext _dbContext;

	public InvoiceNumberGenerator(AccountingDbContext dbContext)
	{
		_dbContext = dbContext;
	}

	public async Task<InvoiceNumber> NextAsync(
		int year,
		CancellationToken cancellationToken = default)
	{
		if (_dbContext.Database.CurrentTransaction is null)
			throw new InvalidOperationException(
				"Invoice numbers must be taken inside a transaction to stay gap-free.");

		var numbers = await _dbContext.Database
			.SqlQuery<long>($"""
				INSERT INTO accounting.invoice_number_counters (year, last_number)
				VALUES ({year}, 1)
				ON CONFLICT (year)
				DO UPDATE SET last_number = invoice_number_counters.last_number + 1
				RETURNING last_number AS "Value"
				""")
			.ToListAsync(cancellationToken);

		return InvoiceNumber.Create(
			year,
			numbers.Single());
	}
}
