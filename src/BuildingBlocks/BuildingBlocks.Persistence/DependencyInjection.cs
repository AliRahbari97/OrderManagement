using BuildingBlocks.Application.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace BuildingBlocks.Persistence;

public static class DependencyInjection
{
	public static IServiceCollection AddEfCoreUnitOfWork<TDbContext>(
		this IServiceCollection services)
		where TDbContext : DbContext
	{
		services.AddScoped<IUnitOfWork, EfCoreUnitOfWork<TDbContext>>();

		return services;
	}

	/// <summary>Registers <see cref="ITransactionLock"/> for a context that uses PostgreSQL.</summary>
	public static IServiceCollection AddPostgresTransactionLock<TDbContext>(
		this IServiceCollection services)
		where TDbContext : DbContext
	{
		services.AddScoped<ITransactionLock, PostgresTransactionLock<TDbContext>>();

		return services;
	}
}
