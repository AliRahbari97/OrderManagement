using BuildingBlocks.Contracts.Ordering;
using BuildingBlocks.Inbox;
using BuildingBlocks.Messaging.RabbitMq;
using BuildingBlocks.Outbox;
using BuildingBlocks.Persistence;
using Discount.Application.Cancellations.IntegrationEvents;
using Discount.Application.Evaluations.IntegrationEvents;
using Discount.Application.Interfaces;
using Discount.Application.Queries;
using Discount.Infrastructure.Outbox;
using Discount.Infrastructure.Persistence.Queries;
using Discount.Infrastructure.Persistence.Repositories;
using Discount.Infrastructure.Persistence;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.DependencyInjection;

namespace Discount.Infrastructure;

public static class DependencyInjection
{
	public const string ConnectionStringName = "DiscountDb";

	public static IServiceCollection AddDiscountInfrastructure(
		this IServiceCollection services,
		IConfiguration configuration)
	{
		var connectionString = configuration.GetConnectionString(ConnectionStringName)
			?? throw new InvalidOperationException(
				$"Connection string '{ConnectionStringName}' is not configured.");

		services.AddDbContext<DiscountDbContext>(options =>
			DiscountDbContextOptions.Configure(
				options,
				connectionString));

		services.TryAddSingleton(TimeProvider.System);

		services.AddEfCoreUnitOfWork<DiscountDbContext>();
		services.AddInbox<DiscountDbContext>();
		services.AddDatabaseHealthCheck<DiscountDbContext>("postgresql");
		services.AddPostgresTransactionLock<DiscountDbContext>();
		services.AddScoped<ICouponRepository, CouponRepository>();
		services.AddScoped<ICouponRedemptionRepository, CouponRedemptionRepository>();
		services.AddScoped<IPromotionRepository, PromotionRepository>();
		services.AddScoped<IDiscountEvaluationRepository, DiscountEvaluationRepository>();
		services.AddScoped<IOrderCancellationRepository, OrderCancellationRepository>();
		services.AddScoped<IDiscountQueries, DiscountQueries>();

		services.AddRabbitMqMessaging(configuration);

		services.AddIntegrationEventConsumer<OrderPlacedV1, OrderPlacedHandler>(
			"discount.order-placed");

		services.AddIntegrationEventConsumer<OrderCancelledV1, OrderCancelledHandler>(
			"discount.order-cancelled");

		services.AddTransactionalOutbox<DiscountDbContext, DiscountDomainEventMapper>(configuration);

		return services;
	}
}
