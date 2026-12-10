using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ordering.Domain.Entities.Orders;

namespace Ordering.Infrastructure.Persistence.Configurations;

internal sealed class OrderConfiguration : IEntityTypeConfiguration<Order>
{
	public void Configure(EntityTypeBuilder<Order> builder)
	{
		builder.ToTable("orders");

		builder.HasKey(order => order.Id);

		builder.Property(order => order.Id)
			.ValueGeneratedNever();

		builder.Property(order => order.CustomerId);

		builder.Property(order => order.Status)
			.HasConversion<string>()
			.HasMaxLength(20);

		builder.Property(order => order.Currency)
			.HasMaxLength(3);

		builder.Property(order => order.CouponCode)
			.HasMaxLength(50);

		builder.Property(order => order.RejectionReason)
			.HasMaxLength(500);

		builder.Property<uint>("RowVersion")
			.IsRowVersion();

		builder.ComplexProperty(order => order.ShippingAddress, address =>
		{
			address.Property(x => x.Country).HasColumnName("shipping_country").HasMaxLength(100);
			address.Property(x => x.City).HasColumnName("shipping_city").HasMaxLength(100);
			address.Property(x => x.Street).HasColumnName("shipping_street").HasMaxLength(200);
			address.Property(x => x.PostalCode).HasColumnName("shipping_postal_code").HasMaxLength(20);
		});

		builder.ComplexProperty(order => order.AppliedDiscount, discount =>
		{
			discount.ComplexProperty(x => x.Amount, amount =>
			{
				amount.Property(x => x.Amount).HasColumnName("discount_amount").HasPrecision(18, 2);
				amount.Property(x => x.Currency).HasColumnName("discount_currency").HasMaxLength(3);
			});

			discount.Property(x => x.CouponCode).HasColumnName("discount_coupon_code").HasMaxLength(50);
			discount.Property(x => x.Description).HasColumnName("discount_description").HasMaxLength(200);
		});

		builder.HasMany(order => order.Items)
			.WithOne()
			.HasForeignKey(OrderItemConfiguration.OrderIdColumn)
			.IsRequired()
			.OnDelete(DeleteBehavior.Cascade);

		builder.Navigation(order => order.Items)
			.UsePropertyAccessMode(PropertyAccessMode.Field);

		builder.Ignore(order => order.Subtotal);
		builder.Ignore(order => order.Discount);
		builder.Ignore(order => order.Total);
		builder.Ignore(order => order.DomainEvents);
	}
}
