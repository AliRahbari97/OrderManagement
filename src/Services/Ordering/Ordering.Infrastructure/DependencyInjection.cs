using BuildingBlocks.Application.Persistence;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Ordering.Application.Interfaces;
using Ordering.Application.Orders.Queries;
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

		services.AddScoped<IUnitOfWork, UnitOfWork>();
		services.AddScoped<IOrderRepository, OrderRepository>();
		services.AddScoped<IOrderQueries, OrderQueries>();

		return services;
	}
}
