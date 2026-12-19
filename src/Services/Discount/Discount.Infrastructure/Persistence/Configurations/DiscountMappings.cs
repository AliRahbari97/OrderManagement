using BuildingBlocks.Domain;
using Discount.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;

namespace Discount.Infrastructure.Persistence.Configurations;

/// <summary>Column mappings for the value objects shared by coupons and promotions.</summary>
internal static class DiscountMappings
{
	public static void MapDiscountValue(ComplexPropertyBuilder<DiscountValue> value)
	{
		value.Property(x => x.Type).HasColumnName("discount_type").HasConversion<string>().HasMaxLength(20);
		value.Property(x => x.Amount).HasColumnName("discount_value").HasPrecision(18, 2);
		value.Property(x => x.Currency).HasColumnName("discount_currency").HasMaxLength(3);
	}

	public static void MapValidity(ComplexPropertyBuilder<ValidityPeriod> validity)
	{
		validity.Property(x => x.StartsOnUtc).HasColumnName("starts_on_utc");
		validity.Property(x => x.EndsOnUtc).HasColumnName("ends_on_utc");
	}

	public static void MapMinimumOrderAmount(ComplexPropertyBuilder<Money> amount)
	{
		amount.Property(x => x.Amount).HasColumnName("minimum_order_amount").HasPrecision(18, 2);
		amount.Property(x => x.Currency).HasColumnName("minimum_order_currency").HasMaxLength(3);
	}
}
