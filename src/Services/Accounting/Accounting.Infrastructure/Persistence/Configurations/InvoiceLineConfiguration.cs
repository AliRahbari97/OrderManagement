using Accounting.Domain.Entities.Invoices;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;

namespace Accounting.Infrastructure.Persistence.Configurations;

internal sealed class InvoiceLineConfiguration : IEntityTypeConfiguration<InvoiceLine>
{
	public const string InvoiceIdColumn = "InvoiceId";

	public void Configure(EntityTypeBuilder<InvoiceLine> builder)
	{
		builder.ToTable("invoice_lines");

		builder.HasKey(line => line.Id);

		builder.Property(line => line.Id)
			.ValueGeneratedNever();

		builder.ComplexProperty(line => line.UnitPrice, price =>
		{
			price.Property(x => x.Amount).HasColumnName("unit_price").HasPrecision(18, 2);
			price.Property(x => x.Currency).HasColumnName("currency").HasMaxLength(3);
		});

		builder.Ignore(line => line.Total);
	}
}
