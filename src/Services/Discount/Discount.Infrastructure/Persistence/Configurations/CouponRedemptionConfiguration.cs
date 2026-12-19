using Discount.Domain.Entities.Coupons;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;

namespace Discount.Infrastructure.Persistence.Configurations;

internal sealed class CouponRedemptionConfiguration : IEntityTypeConfiguration<CouponRedemption>
{
	public void Configure(EntityTypeBuilder<CouponRedemption> builder)
	{
		builder.ToTable("coupon_redemptions");

		builder.HasKey(redemption => redemption.Id);

		builder.Property(redemption => redemption.Id)
			.ValueGeneratedNever();

		// Separate aggregates reference each other by id only; the foreign key just protects integrity.
		builder.HasOne<Coupon>()
			.WithMany()
			.HasForeignKey(redemption => redemption.CouponId)
			.OnDelete(DeleteBehavior.Restrict);

		// A coupon is redeemed at most once per order.
		builder.HasIndex(redemption => redemption.OrderId)
			.IsUnique();

		// Backs the per-customer limit query.
		builder.HasIndex(redemption => new { redemption.CouponId, redemption.CustomerId });

		builder.Property(redemption => redemption.Status)
			.HasConversion<string>()
			.HasMaxLength(20);

		builder.ComplexProperty(redemption => redemption.DiscountAmount, amount =>
		{
			amount.Property(x => x.Amount).HasColumnName("discount_amount").HasPrecision(18, 2);
			amount.Property(x => x.Currency).HasColumnName("discount_currency").HasMaxLength(3);
		});

		builder.Ignore(redemption => redemption.DomainEvents);
	}
}
