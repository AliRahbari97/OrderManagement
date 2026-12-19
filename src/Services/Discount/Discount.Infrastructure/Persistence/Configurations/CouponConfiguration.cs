using Discount.Domain.Entities.Coupons;
using Discount.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;

namespace Discount.Infrastructure.Persistence.Configurations;

internal sealed class CouponConfiguration : IEntityTypeConfiguration<Coupon>
{
	public void Configure(EntityTypeBuilder<Coupon> builder)
	{
		builder.ToTable("coupons");

		builder.HasKey(coupon => coupon.Id);

		builder.Property(coupon => coupon.Id)
			.ValueGeneratedNever();

		builder.Property(coupon => coupon.Code)
			.HasMaxLength(CouponCode.MaxLength)
			.HasConversion(
				code => code.Value,
				value => CouponCode.Create(value));

		builder.HasIndex(coupon => coupon.Code)
			.IsUnique();

		builder.Property(coupon => coupon.Description)
			.HasMaxLength(Coupon.MaxDescriptionLength);

		builder.Property<uint>("RowVersion")
			.IsRowVersion();

		builder.ComplexProperty(coupon => coupon.Value, DiscountMappings.MapDiscountValue);
		builder.ComplexProperty(coupon => coupon.Validity, DiscountMappings.MapValidity);
		builder.ComplexProperty(coupon => coupon.MinimumOrderAmount, DiscountMappings.MapMinimumOrderAmount);

		builder.Ignore(coupon => coupon.DomainEvents);
	}
}
