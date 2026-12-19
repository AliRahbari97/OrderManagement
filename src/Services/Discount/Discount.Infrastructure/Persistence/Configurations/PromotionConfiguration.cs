using Discount.Domain.Entities.Promotions;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;

namespace Discount.Infrastructure.Persistence.Configurations;

internal sealed class PromotionConfiguration : IEntityTypeConfiguration<Promotion>
{
	public void Configure(EntityTypeBuilder<Promotion> builder)
	{
		builder.ToTable("promotions");

		builder.HasKey(promotion => promotion.Id);

		builder.Property(promotion => promotion.Id)
			.ValueGeneratedNever();

		builder.Property(promotion => promotion.Name)
			.HasMaxLength(Promotion.MaxNameLength);

		builder.HasIndex(promotion => promotion.IsActive);

		builder.Property<uint>("RowVersion")
			.IsRowVersion();

		builder.ComplexProperty(promotion => promotion.Value, DiscountMappings.MapDiscountValue);
		builder.ComplexProperty(promotion => promotion.Validity, DiscountMappings.MapValidity);
		builder.ComplexProperty(promotion => promotion.MinimumOrderAmount, DiscountMappings.MapMinimumOrderAmount);

		builder.Ignore(promotion => promotion.DomainEvents);
	}
}
