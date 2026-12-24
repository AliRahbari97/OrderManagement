using BuildingBlocks.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace BuildingBlocks.Outbox;

public static class DependencyInjection
{
	/// <summary>
	/// Registers the outbox writer as a unit of work hook and the background dispatcher for <typeparamref name="TDbContext"/>.
	/// The context must apply <see cref="OutboxMessageConfiguration"/> and use the snake_case naming convention.
	/// An <c>IEventBus</c> must be registered separately.
	/// </summary>
	public static IServiceCollection AddTransactionalOutbox<TDbContext, TMapper>(
		this IServiceCollection services,
		IConfiguration configuration)
		where TDbContext : DbContext
		where TMapper : class, IDomainEventMapper
	{
		services.Configure<OutboxOptions>(
			configuration.GetSection(OutboxOptions.SectionName));

		services.TryAddSingleton(TimeProvider.System);
		services.AddSingleton<IDomainEventMapper, TMapper>();
		services.AddScoped<IBeforeCommitHook<TDbContext>, DomainEventOutboxWriter<TDbContext>>();
		services.AddHostedService<OutboxDispatcher<TDbContext>>();

		return services;
	}
}
