using Accounting.Application.Queries;
using Accounting.Domain.Entities.CreditNotes;
using Accounting.Domain.Entities.Invoices;
using Accounting.Domain.Enums;
using Accounting.Domain.ValueObjects;
using BuildingBlocks.Application.Queries;
using Microsoft.EntityFrameworkCore;

namespace Accounting.Infrastructure.Persistence.Queries;

internal sealed class AccountingQueries : IAccountingQueries
{
	private readonly AccountingDbContext _dbContext;

	public AccountingQueries(AccountingDbContext dbContext)
	{
		_dbContext = dbContext;
	}

	public Task<InvoiceDto?> GetInvoiceAsync(
		Guid invoiceId,
		CancellationToken cancellationToken = default)
	{
		return ProjectInvoices(_dbContext.Invoices.Where(invoice => invoice.Id == invoiceId))
			.SingleOrDefaultAsync(cancellationToken);
	}

	public Task<InvoiceDto?> GetInvoiceByOrderAsync(
		Guid orderId,
		CancellationToken cancellationToken = default)
	{
		return ProjectInvoices(_dbContext.Invoices.Where(invoice => invoice.OrderId == orderId))
			.SingleOrDefaultAsync(cancellationToken);
	}

	public async Task<PagedResult<InvoiceSummaryDto>> ListInvoicesAsync(
		Guid? customerId,
		PageRequest page,
		CancellationToken cancellationToken = default)
	{
		var invoices = _dbContext.Invoices.AsNoTracking();

		if (customerId is not null)
			invoices = invoices.Where(invoice => invoice.CustomerId == customerId);

		var totalCount = await invoices.CountAsync(cancellationToken);

		var items = await invoices
			.OrderByDescending(invoice => invoice.Id)
			.Skip(page.Skip)
			.Take(page.PageSize)
			.Select(invoice => new InvoiceSummaryDto(
				invoice.Id,
				invoice.Number.Value,
				invoice.OrderId,
				invoice.CustomerId,
				invoice.Status.ToString(),
				invoice.Currency,
				invoice.IssuedOnUtc,
				Math.Round(invoice.Lines.Sum(line => line.UnitPrice.Amount * line.Quantity), 2),
				invoice.Discount.Amount))
			.ToListAsync(cancellationToken);

		return new PagedResult<InvoiceSummaryDto>(
			items,
			page.Page,
			page.PageSize,
			totalCount);
	}

	public Task<CreditNoteDto?> GetCreditNoteAsync(
		Guid creditNoteId,
		CancellationToken cancellationToken = default)
	{
		return ProjectCreditNotes(_dbContext.CreditNotes.Where(creditNote => creditNote.Id == creditNoteId))
			.SingleOrDefaultAsync(cancellationToken);
	}

	public Task<CreditNoteDto?> GetCreditNoteByOrderAsync(
		Guid orderId,
		CancellationToken cancellationToken = default)
	{
		return ProjectCreditNotes(_dbContext.CreditNotes.Where(creditNote => creditNote.OrderId == orderId))
			.SingleOrDefaultAsync(cancellationToken);
	}

	public async Task<PagedResult<CreditNoteDto>> ListCreditNotesAsync(
		Guid? customerId,
		PageRequest page,
		CancellationToken cancellationToken = default)
	{
		var creditNotes = _dbContext.CreditNotes.AsQueryable();

		if (customerId is not null)
			creditNotes = creditNotes.Where(creditNote => creditNote.CustomerId == customerId);

		var totalCount = await creditNotes.CountAsync(cancellationToken);

		var items = await ProjectCreditNotes(creditNotes
				.OrderByDescending(creditNote => creditNote.Id)
				.Skip(page.Skip)
				.Take(page.PageSize))
			.ToListAsync(cancellationToken);

		return new PagedResult<CreditNoteDto>(
			items,
			page.Page,
			page.PageSize,
			totalCount);
	}

	public async Task<PagedResult<JournalEntryDto>> ListJournalEntriesAsync(
		PageRequest page,
		CancellationToken cancellationToken = default)
	{
		var totalCount = await _dbContext.JournalEntries.CountAsync(cancellationToken);

		var entries = await _dbContext.JournalEntries
			.AsNoTracking()
			.OrderByDescending(entry => entry.Id)
			.Skip(page.Skip)
			.Take(page.PageSize)
			.Select(entry => new
			{
				entry.Id,
				entry.Reference,
				entry.Description,
				entry.Currency,
				entry.PostedOnUtc,
				Lines = entry.Lines
					.OrderBy(line => line.Id)
					.Select(line => new
					{
						line.AccountCode,
						line.Side,
						line.Amount.Amount
					})
					.ToList()
			})
			.ToListAsync(cancellationToken);

		var items = entries
			.Select(entry => new JournalEntryDto(
				entry.Id,
				entry.Reference,
				entry.Description,
				entry.Currency,
				entry.PostedOnUtc,
				entry.Lines
					.Select(line => new JournalEntryLineDto(
						line.AccountCode,
						LedgerAccount.FromCode(line.AccountCode).Name,
						line.Side.ToString(),
						line.Amount))
					.ToList()))
			.ToList();

		return new PagedResult<JournalEntryDto>(
			items,
			page.Page,
			page.PageSize,
			totalCount);
	}

	public async Task<TrialBalanceDto> GetTrialBalanceAsync(
		CancellationToken cancellationToken = default)
	{
		var totals = await _dbContext.JournalEntries
			.AsNoTracking()
			.SelectMany(entry => entry.Lines)
			.GroupBy(line => new
			{
				line.AccountCode,
				line.Amount.Currency
			})
			.Select(group => new
			{
				group.Key.AccountCode,
				group.Key.Currency,
				Debit = group
					.Where(line => line.Side == EntrySide.Debit)
					.Sum(line => line.Amount.Amount),
				Credit = group
					.Where(line => line.Side == EntrySide.Credit)
					.Sum(line => line.Amount.Amount)
			})
			.ToListAsync(cancellationToken);

		var lines = totals
			.OrderBy(total => total.AccountCode)
			.ThenBy(total => total.Currency)
			.Select(total => new TrialBalanceLineDto(
				total.AccountCode,
				LedgerAccount.FromCode(total.AccountCode).Name,
				total.Currency,
				total.Debit,
				total.Credit))
			.ToList();

		return new TrialBalanceDto(lines);
	}

	private static IQueryable<CreditNoteDto> ProjectCreditNotes(IQueryable<CreditNote> creditNotes)
	{
		return creditNotes
			.AsNoTracking()
			.Select(creditNote => new CreditNoteDto(
				creditNote.Id,
				creditNote.Number.Value,
				creditNote.InvoiceId,
				creditNote.InvoiceNumber.Value,
				creditNote.OrderId,
				creditNote.CustomerId,
				creditNote.Currency,
				creditNote.IssuedOnUtc,
				creditNote.Subtotal.Amount,
				creditNote.Discount.Amount));
	}

	private static IQueryable<InvoiceDto> ProjectInvoices(IQueryable<Invoice> invoices)
	{
		return invoices
			.AsNoTracking()
			.Select(invoice => new InvoiceDto(
				invoice.Id,
				invoice.Number.Value,
				invoice.OrderId,
				invoice.CustomerId,
				invoice.Status.ToString(),
				invoice.Currency,
				invoice.IssuedOnUtc,
				Math.Round(invoice.Lines.Sum(line => line.UnitPrice.Amount * line.Quantity), 2),
				invoice.Discount.Amount,
				invoice.Lines
					.OrderBy(line => line.Id)
					.Select(line => new InvoiceLineDto(
						line.ProductId,
						line.UnitPrice.Amount,
						line.Quantity))
					.ToList()));
	}
}
