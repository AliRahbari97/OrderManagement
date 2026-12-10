using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ordering.Domain.Entities.Orders;

namespace Ordering.Infrastructure.Persistence.Configurations;

internal sealed class OrderItemConfiguration : IEntityTypeConfiguration<OrderItem>
{
	public const string OrderIdColumn = "OrderId";

	public void Configure(EntityTypeBuilder<OrderItem> builder)
	{
		builder.ToTable("order_items");

		builder.HasKey(item => item.Id);

		builder.Property(item => item.Id)
			.ValueGeneratedNever();

		builder.Property(item => item.ProductId);

		builder.Property(item => item.Quantity);

		builder.ComplexProperty(item => item.UnitPrice, price =>
		{
			price.Property(x => x.Amount).HasColumnName("unit_price").HasPrecision(18, 2);
			price.Property(x => x.Currency).HasColumnName("currency").HasMaxLength(3);
		});

		builder.HasIndex(OrderIdColumn, nameof(OrderItem.ProductId))
			.IsUnique();

		builder.Ignore(item => item.Total);
	}
}
