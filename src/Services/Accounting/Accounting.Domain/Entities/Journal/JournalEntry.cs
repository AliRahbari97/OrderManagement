using Accounting.Domain.Enums;
using Accounting.Domain.ValueObjects;
using BuildingBlocks.Domain;

namespace Accounting.Domain.Entities.Journal;

public class JournalEntry : AggregateRoot<Guid>
{
	private readonly List<JournalEntryLine> _lines = new();

	private JournalEntry()
	{
		Reference = null!;
		Description = null!;
		Currency = null!;
	}

	public string Reference { get; private set; }

	public string Description { get; private set; }

	public string Currency { get; private set; }

	public DateTime PostedOnUtc { get; private set; }

	public IReadOnlyCollection<JournalEntryLine> Lines =>
		_lines.AsReadOnly();

	public Money TotalDebit =>
		SumOf(EntrySide.Debit);

	public Money TotalCredit =>
		SumOf(EntrySide.Credit);

	public static Builder Create(
		string reference,
		string description,
		string currency,
		DateTime postedOnUtc)
	{
		return new Builder(
			reference,
			description,
			currency,
			postedOnUtc);
	}

	private Money SumOf(EntrySide side)
	{
		return _lines
			.Where(line => line.Side == side)
			.Aggregate(
				Money.Zero(Currency),
				(sum, line) => sum + line.Amount);
	}

	public sealed class Builder
	{
		private readonly string _reference;
		private readonly string _description;
		private readonly string _currency;
		private readonly DateTime _postedOnUtc;
		private readonly List<(LedgerAccount Account, EntrySide Side, Money Amount)> _lines = new();

		internal Builder(
			string reference,
			string description,
			string currency,
			DateTime postedOnUtc)
		{
			if (string.IsNullOrWhiteSpace(reference))
				throw new ArgumentException(
					"Reference is required.",
					nameof(reference));

			if (string.IsNullOrWhiteSpace(description))
				throw new ArgumentException(
					"Description is required.",
					nameof(description));

			_reference = reference.Trim();
			_description = description.Trim();
			_currency = Money.Zero(currency).Currency;
			_postedOnUtc = postedOnUtc;
		}

		public Builder Debit(
			LedgerAccount account,
			Money amount)
		{
			return AddLine(
				account,
				EntrySide.Debit,
				amount);
		}

		public Builder Credit(
			LedgerAccount account,
			Money amount)
		{
			return AddLine(
				account,
				EntrySide.Credit,
				amount);
		}

		public JournalEntry Build()
		{
			if (!_lines.Any(line => line.Side == EntrySide.Debit) ||
				!_lines.Any(line => line.Side == EntrySide.Credit))
				throw new DomainException(
					"A journal entry needs at least one debit and one credit line.");

			var totalDebit = Total(EntrySide.Debit);
			var totalCredit = Total(EntrySide.Credit);

			if (totalDebit != totalCredit)
				throw new DomainException(
					$"Journal entry is not balanced: debits {totalDebit}, credits {totalCredit}.");

			var entry = new JournalEntry
			{
				Id = Guid.CreateVersion7(),
				Reference = _reference,
				Description = _description,
				Currency = _currency,
				PostedOnUtc = _postedOnUtc
			};

			foreach (var (account, side, amount) in _lines)
				entry._lines.Add(new JournalEntryLine(account, side, amount));

			return entry;
		}

		private Builder AddLine(
			LedgerAccount account,
			EntrySide side,
			Money amount)
		{
			ArgumentNullException.ThrowIfNull(account);
			ArgumentNullException.ThrowIfNull(amount);

			if (amount.Currency != _currency)
				throw new DomainException(
					$"Journal entry currency is {_currency} but a line is in {amount.Currency}.");

			if (amount.IsZero)
				throw new DomainException(
					"A journal entry line must have an amount greater than zero.");

			_lines.Add((account, side, amount));

			return this;
		}

		private Money Total(EntrySide side)
		{
			return _lines
				.Where(line => line.Side == side)
				.Aggregate(
					Money.Zero(_currency),
					(sum, line) => sum + line.Amount);
		}
	}
}
