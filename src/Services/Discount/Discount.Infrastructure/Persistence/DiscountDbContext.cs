using BuildingBlocks.Inbox;
using BuildingBlocks.Outbox;
using Discount.Domain.Entities.Cancellations;
using Discount.Domain.Entities.Coupons;
using Discount.Domain.Entities.Evaluations;
using Discount.Domain.Entities.Promotions;
using Microsoft.EntityFrameworkCore;

namespace Discount.Infrastructure.Persistence;

public sealed class DiscountDbContext : DbContext
{
	public const string Schema = "discount";

	public DiscountDbContext(DbContextOptions<DiscountDbContext> options)
		: base(options)
	{
	}

	public DbSet<Coupon> Coupons => Set<Coupon>();

	public DbSet<CouponRedemption> CouponRedemptions => Set<CouponRedemption>();

	public DbSet<Promotion> Promotions => Set<Promotion>();

	public DbSet<DiscountEvaluation> DiscountEvaluations => Set<DiscountEvaluation>();

	public DbSet<OrderCancellation> OrderCancellations => Set<OrderCancellation>();

	public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

	protected override void OnModelCreating(ModelBuilder modelBuilder)
	{
		modelBuilder.HasDefaultSchema(Schema);

		modelBuilder.ApplyConfigurationsFromAssembly(typeof(DiscountDbContext).Assembly);
		modelBuilder.ApplyConfiguration(new InboxMessageConfiguration());
		modelBuilder.ApplyConfiguration(new OutboxMessageConfiguration());
	}
}
