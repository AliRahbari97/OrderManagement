using BuildingBlocks.Contracts.Discount;
using BuildingBlocks.Inbox;
using BuildingBlocks.Messaging.RabbitMq;
using BuildingBlocks.Outbox;
using BuildingBlocks.Persistence;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.DependencyInjection;
using Ordering.Application.Interfaces;
using Ordering.Application.Orders.IntegrationEvents;
using Ordering.Application.Orders.Queries;
using Ordering.Infrastructure.Outbox;
using Ordering.Infrastructure.Persistence.Queries;
using Ordering.Infrastructure.Persistence.Repositories;
using Ordering.Infrastructure.Persistence;

namespace Ordering.Infrastructure;

public static class DependencyInjection
{
	public const string ConnectionStringName = "OrderingDb";

	public static IServiceCollection AddOrderingInfrastructure(
		this IServiceCollection services,
		IConfiguration configuration)
	{
		var connectionString = configuration.GetConnectionString(ConnectionStringName)
			?? throw new InvalidOperationException(
				$"Connection string '{ConnectionStringName}' is not configured.");

		services.AddDbContext<OrderingDbContext>(options =>
			OrderingDbContextOptions.Configure(
				options,
				connectionString));

		services.TryAddSingleton(TimeProvider.System);

		services.AddEfCoreUnitOfWork<OrderingDbContext>();
		services.AddInbox<OrderingDbContext>();
		services.AddDatabaseHealthCheck<OrderingDbContext>("postgresql");
		services.AddScoped<IOrderRepository, OrderRepository>();
		services.AddScoped<IOrderQueries, OrderQueries>();

		services.AddOrderingMessaging(configuration);

		return services;
	}

	private static void AddOrderingMessaging(
		this IServiceCollection services,
		IConfiguration configuration)
	{
		services.AddRabbitMqMessaging(configuration);

		services.AddIntegrationEventConsumer<DiscountAppliedV1, DiscountAppliedHandler>(
			"ordering.discount-applied");

		services.AddIntegrationEventConsumer<CouponRejectedV1, CouponRejectedHandler>(
			"ordering.coupon-rejected");

		services.AddTransactionalOutbox<OrderingDbContext, OrderingDomainEventMapper>(configuration);
	}
}
