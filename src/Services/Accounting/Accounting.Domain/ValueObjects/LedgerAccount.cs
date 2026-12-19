using BuildingBlocks.Domain;

namespace Accounting.Domain.ValueObjects;

public sealed class LedgerAccount : ValueObject
{
	public static readonly LedgerAccount AccountsReceivable = new("1100", "Accounts Receivable");
	public static readonly LedgerAccount SalesRevenue = new("4000", "Sales Revenue");
	public static readonly LedgerAccount SalesDiscounts = new("4100", "Sales Discounts");

	private static readonly IReadOnlyDictionary<string, LedgerAccount> AccountsByCode =
		new[] { AccountsReceivable, SalesRevenue, SalesDiscounts }
			.ToDictionary(account => account.Code);

	private LedgerAccount(
		string code,
		string name)
	{
		Code = code;
		Name = name;
	}

	public string Code { get; }

	public string Name { get; }

	public static IReadOnlyCollection<LedgerAccount> All =>
		AccountsByCode.Values.ToList();

	public static LedgerAccount FromCode(string code)
	{
		return AccountsByCode.TryGetValue(code, out var account)
			? account
			: throw new ArgumentException(
				$"Ledger account '{code}' does not exist.",
				nameof(code));
	}

	public override string ToString()
	{
		return $"{Code} {Name}";
	}

	protected override IEnumerable<object?> GetEqualityComponents()
	{
		yield return Code;
	}
}
