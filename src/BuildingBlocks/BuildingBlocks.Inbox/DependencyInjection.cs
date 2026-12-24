using BuildingBlocks.Messaging;
using BuildingBlocks.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace BuildingBlocks.Inbox;

public static class DependencyInjection
{
	/// <summary>
	/// Records every handled message in <typeparamref name="TDbContext"/> and lets consumers skip duplicates.
	/// The context must apply <see cref="InboxMessageConfiguration"/>.
	/// </summary>
	public static IServiceCollection AddInbox<TDbContext>(
		this IServiceCollection services)
		where TDbContext : DbContext
	{
		services.TryAddSingleton(TimeProvider.System);
		services.TryAddScoped<IncomingMessageAccessor>();
		services.AddScoped<IBeforeCommitHook<TDbContext>, InboxRecorder<TDbContext>>();
		services.AddScoped<IInbox, EfCoreInbox<TDbContext>>();

		return services;
	}
}
