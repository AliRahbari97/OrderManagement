using System.Reflection;
using BuildingBlocks.Application.Commands.Decorators;
using BuildingBlocks.Application.Commands;
using BuildingBlocks.Application.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Ordering.Application.Interfaces;
using Ordering.Application.Orders.Commands;
using Ordering.Application.Tests.Fakes;

namespace Ordering.Application.Tests.Abstractions;

public class DependencyInjectionTests
{
	private readonly ServiceProvider _provider;

	public DependencyInjectionTests()
	{
		var services = new ServiceCollection();

		services.AddLogging();
		services.AddScoped<IOrderRepository, FakeOrderRepository>();
		services.AddScoped<IUnitOfWork, FakeUnitOfWork>();
		services.AddOrderingApplication();

		_provider = services.BuildServiceProvider(new ServiceProviderOptions
		{
			ValidateOnBuild = true,
			ValidateScopes = true
		});
	}

	[Fact]
	public void CommandHandler_ShouldBeWrappedInLoggingThenUnitOfWork()
	{
		using var scope = _provider.CreateScope();

		var handler = scope.ServiceProvider
			.GetRequiredService<ICommandHandler<PlaceOrderCommand>>();

		var logging = Assert.IsType<LoggingCommandHandlerDecorator<PlaceOrderCommand>>(handler);
		var unitOfWork = Assert.IsType<UnitOfWorkCommandHandlerDecorator<PlaceOrderCommand>>(InnerOf(logging));

		Assert.IsType<PlaceOrderCommandHandler>(InnerOf(unitOfWork));
	}

	[Fact]
	public void CommandHandlerWithResult_ShouldBeWrappedInLoggingThenUnitOfWork()
	{
		using var scope = _provider.CreateScope();

		var handler = scope.ServiceProvider
			.GetRequiredService<ICommandHandler<CreateOrderCommand, Guid>>();

		var logging = Assert.IsType<LoggingCommandHandlerDecorator<CreateOrderCommand, Guid>>(handler);
		var unitOfWork = Assert.IsType<UnitOfWorkCommandHandlerDecorator<CreateOrderCommand, Guid>>(InnerOf(logging));

		Assert.IsType<CreateOrderCommandHandler>(InnerOf(unitOfWork));
	}

	private static object InnerOf(object decorator)
	{
		return decorator.GetType()
			.GetField("_inner", BindingFlags.Instance | BindingFlags.NonPublic)!
			.GetValue(decorator)!;
	}
}
