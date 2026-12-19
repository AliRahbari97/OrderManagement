using Discount.Domain.Entities.Evaluations;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;

namespace Discount.Infrastructure.Persistence.Configurations;

internal sealed class DiscountEvaluationConfiguration : IEntityTypeConfiguration<DiscountEvaluation>
{
	public void Configure(EntityTypeBuilder<DiscountEvaluation> builder)
	{
		builder.ToTable("discount_evaluations");

		builder.HasKey(evaluation => evaluation.Id);

		builder.Property(evaluation => evaluation.Id)
			.ValueGeneratedNever();

		// One evaluation per order: the database backs the idempotency check of the handler.
		builder.HasIndex(evaluation => evaluation.OrderId)
			.IsUnique();

		builder.Property(evaluation => evaluation.Outcome)
			.HasConversion<string>()
			.HasMaxLength(20);

		builder.Property(evaluation => evaluation.RequestedCouponCode)
			.HasMaxLength(50);

		builder.Property(evaluation => evaluation.AppliedCouponCode)
			.HasMaxLength(50);

		builder.Property(evaluation => evaluation.Description)
			.HasMaxLength(200);

		builder.Property(evaluation => evaluation.RejectionReason)
			.HasMaxLength(500);

		builder.ComplexProperty(evaluation => evaluation.Subtotal, amount =>
		{
			amount.Property(x => x.Amount).HasColumnName("subtotal").HasPrecision(18, 2);
			amount.Property(x => x.Currency).HasColumnName("currency").HasMaxLength(3);
		});

		builder.ComplexProperty(evaluation => evaluation.Discount, amount =>
		{
			amount.Property(x => x.Amount).HasColumnName("discount_amount").HasPrecision(18, 2);
			amount.Property(x => x.Currency).HasColumnName("discount_currency").HasMaxLength(3);
		});

		builder.Ignore(evaluation => evaluation.DomainEvents);
	}
}
