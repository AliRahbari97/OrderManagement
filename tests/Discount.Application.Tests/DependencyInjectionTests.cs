using BuildingBlocks.Application.Commands.Decorators;
using BuildingBlocks.Application.Commands;
using BuildingBlocks.Application.Persistence;
using Discount.Application.Coupons.Commands;
using Discount.Application.Evaluations.Commands;
using Discount.Application.Interfaces;
using Discount.Application.Tests.Fakes;
using Microsoft.Extensions.DependencyInjection;

namespace Discount.Application.Tests;

public class DependencyInjectionTests
{
	[Fact]
	public void CommandHandlers_ShouldResolveWithDecorators()
	{
		var services = new ServiceCollection();

		services.AddLogging();
		services.AddSingleton<TimeProvider>(new FixedTimeProvider(DateTimeOffset.UtcNow));
		services.AddScoped<ICouponRepository, FakeCouponRepository>();
		services.AddScoped<ICouponRedemptionRepository, FakeCouponRedemptionRepository>();
		services.AddScoped<IPromotionRepository, FakePromotionRepository>();
		services.AddScoped<IDiscountEvaluationRepository, FakeDiscountEvaluationRepository>();
		services.AddScoped<IOrderCancellationRepository, FakeOrderCancellationRepository>();
		services.AddScoped<ITransactionLock, FakeTransactionLock>();
		services.AddScoped<IUnitOfWork, NoOpUnitOfWork>();
		services.AddDiscountApplication();

		using var provider = services.BuildServiceProvider(new ServiceProviderOptions
		{
			ValidateOnBuild = true,
			ValidateScopes = true
		});

		using var scope = provider.CreateScope();

		Assert.IsType<LoggingCommandHandlerDecorator<EvaluateOrderDiscountCommand>>(
			scope.ServiceProvider.GetRequiredService<ICommandHandler<EvaluateOrderDiscountCommand>>());

		Assert.IsType<LoggingCommandHandlerDecorator<CreateCouponCommand, Guid>>(
			scope.ServiceProvider.GetRequiredService<ICommandHandler<CreateCouponCommand, Guid>>());
	}

	private sealed class NoOpUnitOfWork : IUnitOfWork
	{
		public Task BeginAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

		public Task CommitAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

		public Task RollbackAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
	}
}
