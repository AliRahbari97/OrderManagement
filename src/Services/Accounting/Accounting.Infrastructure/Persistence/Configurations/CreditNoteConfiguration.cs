using Accounting.Domain.Entities.CreditNotes;
using Accounting.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;

namespace Accounting.Infrastructure.Persistence.Configurations;

internal sealed class CreditNoteConfiguration : IEntityTypeConfiguration<CreditNote>
{
	public void Configure(EntityTypeBuilder<CreditNote> builder)
	{
		builder.ToTable("credit_notes");

		builder.HasKey(creditNote => creditNote.Id);

		builder.Property(creditNote => creditNote.Id)
			.ValueGeneratedNever();

		builder.Property(creditNote => creditNote.Number)
			.HasColumnName("credit_note_number")
			.HasMaxLength(20)
			.HasConversion(
				number => number.Value,
				value => CreditNoteNumber.From(value));

		builder.Property(creditNote => creditNote.InvoiceNumber)
			.HasMaxLength(20)
			.HasConversion(
				number => number.Value,
				value => InvoiceNumber.From(value));

		builder.HasIndex(creditNote => creditNote.Number)
			.IsUnique();

		// A full credit note: at most one per invoice, and so one per order.
		builder.HasIndex(creditNote => creditNote.InvoiceId)
			.IsUnique();

		builder.HasIndex(creditNote => creditNote.OrderId)
			.IsUnique();

		builder.HasIndex(creditNote => creditNote.CustomerId);

		builder.Property(creditNote => creditNote.Currency)
			.HasMaxLength(3);

		builder.ComplexProperty(creditNote => creditNote.Subtotal, amount =>
		{
			amount.Property(x => x.Amount).HasColumnName("subtotal").HasPrecision(18, 2);
			amount.Property(x => x.Currency).HasColumnName("subtotal_currency").HasMaxLength(3);
		});

		builder.ComplexProperty(creditNote => creditNote.Discount, amount =>
		{
			amount.Property(x => x.Amount).HasColumnName("discount_amount").HasPrecision(18, 2);
			amount.Property(x => x.Currency).HasColumnName("discount_currency").HasMaxLength(3);
		});

		builder.Ignore(creditNote => creditNote.Total);
		builder.Ignore(creditNote => creditNote.DomainEvents);
	}
}
