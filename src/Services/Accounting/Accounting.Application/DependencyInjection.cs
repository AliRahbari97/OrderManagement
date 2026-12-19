using BuildingBlocks.Application;
using Microsoft.Extensions.DependencyInjection;

namespace Accounting.Application;

public static class DependencyInjection
{
	public static IServiceCollection AddAccountingApplication(
		this IServiceCollection services)
	{
		services.AddCommandHandlers(typeof(DependencyInjection).Assembly);

		return services;
	}
}
