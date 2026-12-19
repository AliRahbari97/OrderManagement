using Accounting.Domain.Entities.Invoices;
using Accounting.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;

namespace Accounting.Infrastructure.Persistence.Configurations;

internal sealed class InvoiceConfiguration : IEntityTypeConfiguration<Invoice>
{
	public void Configure(EntityTypeBuilder<Invoice> builder)
	{
		builder.ToTable("invoices");

		builder.HasKey(invoice => invoice.Id);

		builder.Property(invoice => invoice.Id)
			.ValueGeneratedNever();

		builder.Property(invoice => invoice.Number)
			.HasColumnName("invoice_number")
			.HasMaxLength(20)
			.HasConversion(
				number => number.Value,
				value => InvoiceNumber.From(value));

		builder.HasIndex(invoice => invoice.Number)
			.IsUnique();

		builder.HasIndex(invoice => invoice.OrderId)
			.IsUnique();

		builder.HasIndex(invoice => invoice.CustomerId);

		builder.Property(invoice => invoice.Currency)
			.HasMaxLength(3);

		builder.Property(invoice => invoice.Status)
			.HasConversion<string>()
			.HasMaxLength(20);

		builder.Property<uint>("RowVersion")
			.IsRowVersion();

		builder.ComplexProperty(invoice => invoice.Discount, discount =>
		{
			discount.Property(x => x.Amount).HasColumnName("discount_amount").HasPrecision(18, 2);
			discount.Property(x => x.Currency).HasColumnName("discount_currency").HasMaxLength(3);
		});

		builder.HasMany(invoice => invoice.Lines)
			.WithOne()
			.HasForeignKey(InvoiceLineConfiguration.InvoiceIdColumn)
			.IsRequired()
			.OnDelete(DeleteBehavior.Cascade);

		builder.Navigation(invoice => invoice.Lines)
			.UsePropertyAccessMode(PropertyAccessMode.Field);

		builder.Ignore(invoice => invoice.Subtotal);
		builder.Ignore(invoice => invoice.Total);
		builder.Ignore(invoice => invoice.DomainEvents);
	}
}
