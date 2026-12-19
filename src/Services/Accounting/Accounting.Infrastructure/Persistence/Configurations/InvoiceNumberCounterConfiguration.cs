using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;

namespace Accounting.Infrastructure.Persistence.Configurations;

internal sealed class InvoiceNumberCounterConfiguration : IEntityTypeConfiguration<InvoiceNumberCounter>
{
	public void Configure(EntityTypeBuilder<InvoiceNumberCounter> builder)
	{
		builder.ToTable("invoice_number_counters");

		builder.HasKey(counter => counter.Year);

		builder.Property(counter => counter.Year)
			.ValueGeneratedNever();
	}
}
