using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;

namespace Ordering.Infrastructure.Outbox;

internal sealed class OutboxMessageConfiguration : IEntityTypeConfiguration<OutboxMessage>
{
	public void Configure(EntityTypeBuilder<OutboxMessage> builder)
	{
		builder.ToTable("outbox_messages");

		builder.HasKey(message => message.Id);

		builder.Property(message => message.Id)
			.ValueGeneratedNever();

		builder.Property(message => message.EventName)
			.HasMaxLength(200);

		builder.Property(message => message.Payload)
			.HasColumnType("jsonb");

		builder.Property(message => message.CorrelationId)
			.HasMaxLength(100);

		builder.Property(message => message.LastError)
			.HasMaxLength(2000);

		builder.HasIndex(message => message.OccurredOnUtc)
			.HasFilter("processed_on_utc IS NULL");
	}
}
