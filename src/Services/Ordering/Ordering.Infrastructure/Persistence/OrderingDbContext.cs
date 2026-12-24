using BuildingBlocks.Inbox;
using BuildingBlocks.Outbox;
using Microsoft.EntityFrameworkCore;
using Ordering.Domain.Entities.Orders;
using Ordering.Infrastructure.Persistence.Configurations;

namespace Ordering.Infrastructure.Persistence;

public sealed class OrderingDbContext : DbContext
{
	public const string Schema = "ordering";

	public OrderingDbContext(DbContextOptions<OrderingDbContext> options)
		: base(options)
	{
	}

	public DbSet<Order> Orders => Set<Order>();

	public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

	protected override void OnModelCreating(ModelBuilder modelBuilder)
	{
		modelBuilder.HasDefaultSchema(Schema);

		modelBuilder.ApplyConfigurationsFromAssembly(typeof(OrderingDbContext).Assembly);
		modelBuilder.ApplyConfiguration(new InboxMessageConfiguration());
		modelBuilder.ApplyConfiguration(new OutboxMessageConfiguration());
	}

	public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
	{
		MarkOrdersWithChangedItemsAsModified();

		return base.SaveChangesAsync(cancellationToken);
	}

	private void MarkOrdersWithChangedItemsAsModified()
	{
		var changedOrderIds = ChangeTracker.Entries<OrderItem>()
			.Where(entry => entry.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
			.Select(entry => entry.Property<Guid>(OrderItemConfiguration.OrderIdColumn).CurrentValue)
			.ToHashSet();

		var unchangedOrders = ChangeTracker.Entries<Order>()
			.Where(entry => entry.State == EntityState.Unchanged)
			.Where(entry => changedOrderIds.Contains(entry.Entity.Id));

		foreach (var order in unchangedOrders)
			order.State = EntityState.Modified;
	}
}
