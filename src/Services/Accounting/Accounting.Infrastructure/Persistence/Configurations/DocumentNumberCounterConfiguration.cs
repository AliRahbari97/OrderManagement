using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;

namespace Accounting.Infrastructure.Persistence.Configurations;

internal sealed class DocumentNumberCounterConfiguration : IEntityTypeConfiguration<DocumentNumberCounter>
{
	public void Configure(EntityTypeBuilder<DocumentNumberCounter> builder)
	{
		builder.ToTable("document_number_counters");

		builder.HasKey(counter => new { counter.Series, counter.Year });

		builder.Property(counter => counter.Series)
			.HasMaxLength(10);

		builder.Property(counter => counter.Year)
			.ValueGeneratedNever();
	}
}
