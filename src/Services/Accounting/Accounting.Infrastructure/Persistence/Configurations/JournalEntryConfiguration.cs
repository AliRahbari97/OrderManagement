using Accounting.Domain.Entities.Journal;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;

namespace Accounting.Infrastructure.Persistence.Configurations;

internal sealed class JournalEntryConfiguration : IEntityTypeConfiguration<JournalEntry>
{
	public void Configure(EntityTypeBuilder<JournalEntry> builder)
	{
		builder.ToTable("journal_entries");

		builder.HasKey(entry => entry.Id);

		builder.Property(entry => entry.Id)
			.ValueGeneratedNever();

		builder.Property(entry => entry.Reference)
			.HasMaxLength(50);

		builder.HasIndex(entry => entry.Reference);

		builder.Property(entry => entry.Description)
			.HasMaxLength(500);

		builder.Property(entry => entry.Currency)
			.HasMaxLength(3);

		builder.HasMany(entry => entry.Lines)
			.WithOne()
			.HasForeignKey(JournalEntryLineConfiguration.JournalEntryIdColumn)
			.IsRequired()
			.OnDelete(DeleteBehavior.Cascade);

		builder.Navigation(entry => entry.Lines)
			.UsePropertyAccessMode(PropertyAccessMode.Field);

		builder.Ignore(entry => entry.TotalDebit);
		builder.Ignore(entry => entry.TotalCredit);
		builder.Ignore(entry => entry.DomainEvents);
	}
}
