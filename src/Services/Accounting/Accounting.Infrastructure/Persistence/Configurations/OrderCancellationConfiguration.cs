using Accounting.Domain.Entities.Cancellations;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;

namespace Accounting.Infrastructure.Persistence.Configurations;

internal sealed class OrderCancellationConfiguration : IEntityTypeConfiguration<OrderCancellation>
{
	public void Configure(EntityTypeBuilder<OrderCancellation> builder)
	{
		builder.ToTable("order_cancellations");

		builder.HasKey(cancellation => cancellation.Id);

		builder.Property(cancellation => cancellation.Id)
			.ValueGeneratedNever();

		builder.HasIndex(cancellation => cancellation.OrderId)
			.IsUnique();

		builder.Ignore(cancellation => cancellation.DomainEvents);
	}
}
