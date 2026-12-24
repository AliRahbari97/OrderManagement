using Accounting.Application.Interfaces;
using Accounting.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;

namespace Accounting.Infrastructure.Persistence;

/// <summary>
/// Gap-free numbers from one counter row per series and year. The row is updated inside the transaction
/// that saves the document: if the save fails the increment rolls back, and two documents of the same
/// series wait for each other on the row, so no number is skipped or used twice.
/// </summary>
internal sealed class DocumentNumberGenerator : IDocumentNumberGenerator
{
	private readonly AccountingDbContext _dbContext;

	public DocumentNumberGenerator(AccountingDbContext dbContext)
	{
		_dbContext = dbContext;
	}

	public async Task<InvoiceNumber> NextInvoiceNumberAsync(
		int year,
		CancellationToken cancellationToken = default)
	{
		return InvoiceNumber.Create(
			year,
			await NextAsync(InvoiceNumber.Series, year, cancellationToken));
	}

	public async Task<CreditNoteNumber> NextCreditNoteNumberAsync(
		int year,
		CancellationToken cancellationToken = default)
	{
		return CreditNoteNumber.Create(
			year,
			await NextAsync(CreditNoteNumber.Series, year, cancellationToken));
	}

	private async Task<long> NextAsync(
		string series,
		int year,
		CancellationToken cancellationToken)
	{
		if (_dbContext.Database.CurrentTransaction is null)
			throw new InvalidOperationException(
				"Document numbers must be taken inside a transaction to stay gap-free.");

		var numbers = await _dbContext.Database
			.SqlQuery<long>($"""
				INSERT INTO accounting.document_number_counters (series, year, last_number)
				VALUES ({series}, {year}, 1)
				ON CONFLICT (series, year)
				DO UPDATE SET last_number = document_number_counters.last_number + 1
				RETURNING last_number AS "Value"
				""")
			.ToListAsync(cancellationToken);

		return numbers.Single();
	}
}
