using Microsoft.Extensions.DependencyInjection;
using Ordering.Application.Abstractions.Decorators;
using Ordering.Application.Abstractions;

namespace Ordering.Application;

public static class DependencyInjection
{
	public static IServiceCollection AddOrderingApplication(
		this IServiceCollection services)
	{
		services.Scan(scan => scan
			.FromAssemblyOf<ApplicationAssemblyMarker>()
			.AddClasses(
				classes => classes
					.AssignableToAny(
						typeof(ICommandHandler<>),
						typeof(ICommandHandler<,>))
					.Where(type => !type.IsGenericTypeDefinition),
				publicOnly: false)
			.AsImplementedInterfaces()
			.WithScopedLifetime());

		services.Decorate(
			typeof(ICommandHandler<>),
			typeof(UnitOfWorkCommandHandlerDecorator<>));

		services.Decorate(
			typeof(ICommandHandler<,>),
			typeof(UnitOfWorkCommandHandlerDecorator<,>));

		services.Decorate(
			typeof(ICommandHandler<>),
			typeof(LoggingCommandHandlerDecorator<>));

		services.Decorate(
			typeof(ICommandHandler<,>),
			typeof(LoggingCommandHandlerDecorator<,>));

		return services;
	}
}

internal sealed class ApplicationAssemblyMarker
{
}
