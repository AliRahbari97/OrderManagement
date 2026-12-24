using Accounting.Application.CreditNotes.Commands;
using Accounting.Application.Interfaces;
using Accounting.Application.Invoices.Commands;
using Accounting.Application.Tests.Fakes;
using BuildingBlocks.Application.Commands.Decorators;
using BuildingBlocks.Application.Commands;
using BuildingBlocks.Application.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace Accounting.Application.Tests;

public class DependencyInjectionTests
{
	[Fact]
	public void IssueInvoiceHandler_ShouldResolveWithDecorators()
	{
		var services = new ServiceCollection();

		services.AddLogging();
		services.AddSingleton<TimeProvider>(new FixedTimeProvider(DateTimeOffset.UtcNow));
		services.AddScoped<IInvoiceRepository, FakeInvoiceRepository>();
		services.AddScoped<IJournalEntryRepository, FakeJournalEntryRepository>();
		services.AddScoped<IDocumentNumberGenerator, FakeDocumentNumberGenerator>();
		services.AddScoped<ICreditNoteRepository, FakeCreditNoteRepository>();
		services.AddScoped<IOrderCancellationRepository, FakeOrderCancellationRepository>();
		services.AddScoped<ITransactionLock, FakeTransactionLock>();
		services.AddScoped<IUnitOfWork, NoOpUnitOfWork>();
		services.AddAccountingApplication();

		using var provider = services.BuildServiceProvider(new ServiceProviderOptions
		{
			ValidateOnBuild = true,
			ValidateScopes = true
		});

		using var scope = provider.CreateScope();

		var handler = scope.ServiceProvider.GetRequiredService<ICommandHandler<IssueInvoiceCommand>>();

		Assert.IsType<LoggingCommandHandlerDecorator<IssueInvoiceCommand>>(handler);

		Assert.IsType<LoggingCommandHandlerDecorator<CancelOrderInvoiceCommand>>(
			scope.ServiceProvider.GetRequiredService<ICommandHandler<CancelOrderInvoiceCommand>>());
	}

	private sealed class NoOpUnitOfWork : IUnitOfWork
	{
		public Task BeginAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

		public Task CommitAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

		public Task RollbackAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
	}
}
