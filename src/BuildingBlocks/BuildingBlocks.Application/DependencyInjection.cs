using System.Reflection;
using BuildingBlocks.Application.Commands.Decorators;
using BuildingBlocks.Application.Commands;
using Microsoft.Extensions.DependencyInjection;

namespace BuildingBlocks.Application;

public static class DependencyInjection
{
	public static IServiceCollection AddCommandHandlers(
		this IServiceCollection services,
		Assembly assembly)
	{
		services.Scan(scan => scan
			.FromAssemblies(assembly)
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
