using Accounting.Domain.Entities.Journal;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;

namespace Accounting.Infrastructure.Persistence.Configurations;

internal sealed class JournalEntryLineConfiguration : IEntityTypeConfiguration<JournalEntryLine>
{
	public const string JournalEntryIdColumn = "JournalEntryId";

	public void Configure(EntityTypeBuilder<JournalEntryLine> builder)
	{
		builder.ToTable("journal_entry_lines");

		builder.HasKey(line => line.Id);

		builder.Property(line => line.Id)
			.ValueGeneratedNever();

		builder.Property(line => line.AccountCode)
			.HasMaxLength(10);

		builder.HasIndex(line => line.AccountCode);

		builder.Property(line => line.Side)
			.HasConversion<string>()
			.HasMaxLength(10);

		builder.ComplexProperty(line => line.Amount, amount =>
		{
			amount.Property(x => x.Amount).HasColumnName("amount").HasPrecision(18, 2);
			amount.Property(x => x.Currency).HasColumnName("currency").HasMaxLength(3);
		});

		builder.Ignore(line => line.Account);
	}
}
