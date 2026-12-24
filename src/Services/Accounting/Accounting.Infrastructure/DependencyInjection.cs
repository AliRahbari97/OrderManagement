using Accounting.Application.CreditNotes.IntegrationEvents;
using Accounting.Application.Interfaces;
using Accounting.Application.Invoices.IntegrationEvents;
using Accounting.Application.Queries;
using Accounting.Infrastructure.Persistence.Queries;
using Accounting.Infrastructure.Persistence.Repositories;
using Accounting.Infrastructure.Persistence;
using BuildingBlocks.Contracts.Ordering;
using BuildingBlocks.Inbox;
using BuildingBlocks.Messaging.RabbitMq;
using BuildingBlocks.Persistence;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.DependencyInjection;

namespace Accounting.Infrastructure;

public static class DependencyInjection
{
	public const string ConnectionStringName = "AccountingDb";

	public static IServiceCollection AddAccountingInfrastructure(
		this IServiceCollection services,
		IConfiguration configuration)
	{
		var connectionString = configuration.GetConnectionString(ConnectionStringName)
			?? throw new InvalidOperationException(
				$"Connection string '{ConnectionStringName}' is not configured.");

		services.AddDbContext<AccountingDbContext>(options =>
			AccountingDbContextOptions.Configure(
				options,
				connectionString));

		services.TryAddSingleton(TimeProvider.System);

		services.AddEfCoreUnitOfWork<AccountingDbContext>();
		services.AddInbox<AccountingDbContext>();
		services.AddDatabaseHealthCheck<AccountingDbContext>("postgresql");
		services.AddPostgresTransactionLock<AccountingDbContext>();
		services.AddScoped<IInvoiceRepository, InvoiceRepository>();
		services.AddScoped<IJournalEntryRepository, JournalEntryRepository>();
		services.AddScoped<ICreditNoteRepository, CreditNoteRepository>();
		services.AddScoped<IOrderCancellationRepository, OrderCancellationRepository>();
		services.AddScoped<IDocumentNumberGenerator, DocumentNumberGenerator>();
		services.AddScoped<IAccountingQueries, AccountingQueries>();

		services.AddRabbitMqMessaging(configuration);

		services.AddIntegrationEventConsumer<OrderConfirmedV1, OrderConfirmedHandler>(
			"accounting.order-confirmed");

		services.AddIntegrationEventConsumer<OrderCancelledV1, OrderCancelledHandler>(
			"accounting.order-cancelled");

		return services;
	}
}
