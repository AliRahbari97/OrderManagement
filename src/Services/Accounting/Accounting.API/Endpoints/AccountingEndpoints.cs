using Accounting.Application.Queries;
using BuildingBlocks.Application.Queries;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Accounting.API.Endpoints;

public static class AccountingEndpoints
{
	public static IEndpointRouteBuilder MapAccountingEndpoints(this IEndpointRouteBuilder app)
	{
		var invoices = app.MapGroup("/api/invoices")
			.WithTags("Invoices");

		invoices.MapGet("/", ListInvoices);
		invoices.MapGet("/{invoiceId:guid}", GetInvoice);
		invoices.MapGet("/by-order/{orderId:guid}", GetInvoiceByOrder);

		var creditNotes = app.MapGroup("/api/credit-notes")
			.WithTags("Credit notes");

		creditNotes.MapGet("/", ListCreditNotes);
		creditNotes.MapGet("/{creditNoteId:guid}", GetCreditNote);
		creditNotes.MapGet("/by-order/{orderId:guid}", GetCreditNoteByOrder);

		var ledger = app.MapGroup("/api/ledger")
			.WithTags("Ledger");

		ledger.MapGet("/journal-entries", ListJournalEntries);
		ledger.MapGet("/trial-balance", GetTrialBalance);

		return app;
	}

	private static async Task<Ok<PagedResult<InvoiceSummaryDto>>> ListInvoices(
		Guid? customerId,
		int? page,
		int? pageSize,
		IAccountingQueries queries,
		CancellationToken cancellationToken)
	{
		var result = await queries.ListInvoicesAsync(
			customerId,
			new PageRequest(
				page ?? 1,
				pageSize ?? PageRequest.DefaultPageSize),
			cancellationToken);

		return TypedResults.Ok(result);
	}

	private static async Task<Results<Ok<InvoiceDto>, NotFound>> GetInvoice(
		Guid invoiceId,
		IAccountingQueries queries,
		CancellationToken cancellationToken)
	{
		var invoice = await queries.GetInvoiceAsync(
			invoiceId,
			cancellationToken);

		return invoice is null
			? TypedResults.NotFound()
			: TypedResults.Ok(invoice);
	}

	private static async Task<Results<Ok<InvoiceDto>, NotFound>> GetInvoiceByOrder(
		Guid orderId,
		IAccountingQueries queries,
		CancellationToken cancellationToken)
	{
		var invoice = await queries.GetInvoiceByOrderAsync(
			orderId,
			cancellationToken);

		return invoice is null
			? TypedResults.NotFound()
			: TypedResults.Ok(invoice);
	}

	private static async Task<Ok<PagedResult<CreditNoteDto>>> ListCreditNotes(
		Guid? customerId,
		int? page,
		int? pageSize,
		IAccountingQueries queries,
		CancellationToken cancellationToken)
	{
		var result = await queries.ListCreditNotesAsync(
			customerId,
			new PageRequest(
				page ?? 1,
				pageSize ?? PageRequest.DefaultPageSize),
			cancellationToken);

		return TypedResults.Ok(result);
	}

	private static async Task<Results<Ok<CreditNoteDto>, NotFound>> GetCreditNote(
		Guid creditNoteId,
		IAccountingQueries queries,
		CancellationToken cancellationToken)
	{
		var creditNote = await queries.GetCreditNoteAsync(
			creditNoteId,
			cancellationToken);

		return creditNote is null
			? TypedResults.NotFound()
			: TypedResults.Ok(creditNote);
	}

	private static async Task<Results<Ok<CreditNoteDto>, NotFound>> GetCreditNoteByOrder(
		Guid orderId,
		IAccountingQueries queries,
		CancellationToken cancellationToken)
	{
		var creditNote = await queries.GetCreditNoteByOrderAsync(
			orderId,
			cancellationToken);

		return creditNote is null
			? TypedResults.NotFound()
			: TypedResults.Ok(creditNote);
	}

	private static async Task<Ok<PagedResult<JournalEntryDto>>> ListJournalEntries(
		int? page,
		int? pageSize,
		IAccountingQueries queries,
		CancellationToken cancellationToken)
	{
		var result = await queries.ListJournalEntriesAsync(
			new PageRequest(
				page ?? 1,
				pageSize ?? PageRequest.DefaultPageSize),
			cancellationToken);

		return TypedResults.Ok(result);
	}

	private static async Task<Ok<TrialBalanceDto>> GetTrialBalance(
		IAccountingQueries queries,
		CancellationToken cancellationToken)
	{
		var trialBalance = await queries.GetTrialBalanceAsync(cancellationToken);

		return TypedResults.Ok(trialBalance);
	}
}
