namespace Accounting.Application.Queries;

public sealed record JournalEntryDto(
	Guid Id,
	string Reference,
	string Description,
	string Currency,
	DateTime PostedOnUtc,
	IReadOnlyList<JournalEntryLineDto> Lines);

public sealed record JournalEntryLineDto(
	string AccountCode,
	string AccountName,
	string Side,
	decimal Amount);

public sealed record TrialBalanceDto(
	IReadOnlyList<TrialBalanceLineDto> Lines)
{
	public decimal TotalDebit => Lines.Sum(line => line.Debit);

	public decimal TotalCredit => Lines.Sum(line => line.Credit);

	public bool IsBalanced => TotalDebit == TotalCredit;
}

public sealed record TrialBalanceLineDto(
	string AccountCode,
	string AccountName,
	string Currency,
	decimal Debit,
	decimal Credit)
{
	public decimal Balance => Debit - Credit;
}
