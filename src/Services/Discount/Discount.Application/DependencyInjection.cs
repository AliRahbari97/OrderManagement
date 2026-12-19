using BuildingBlocks.Application;
using Microsoft.Extensions.DependencyInjection;

namespace Discount.Application;

public static class DependencyInjection
{
	public static IServiceCollection AddDiscountApplication(
		this IServiceCollection services)
	{
		services.AddCommandHandlers(typeof(DependencyInjection).Assembly);

		return services;
	}
}
