using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BuildingBlocks.Inbox;

public sealed class InboxMessageConfiguration : IEntityTypeConfiguration<InboxMessage>
{
	public void Configure(EntityTypeBuilder<InboxMessage> builder)
	{
		builder.ToTable("inbox_messages");

		// Several services consume the same event, and so can several queues of one service: the same message
		// id is processed once per consumer.
		builder.HasKey(message => new { message.MessageId, message.Consumer });

		builder.Property(message => message.MessageId)
			.HasMaxLength(100);

		builder.Property(message => message.Consumer)
			.HasMaxLength(200);

		builder.Property(message => message.EventName)
			.HasMaxLength(200);

		builder.HasIndex(message => message.ProcessedOnUtc);
	}
}
