using Accounting.Application.Interfaces;
using Accounting.Application.Invoices.IntegrationEvents;
using Accounting.Application.Queries;
using Accounting.Infrastructure.Persistence.Queries;
using Accounting.Infrastructure.Persistence.Repositories;
using Accounting.Infrastructure.Persistence;
using BuildingBlocks.Application.Persistence;
using BuildingBlocks.Contracts.Ordering;
using BuildingBlocks.Messaging.RabbitMq;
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

		services.AddScoped<IUnitOfWork, UnitOfWork>();
		services.AddScoped<IInvoiceRepository, InvoiceRepository>();
		services.AddScoped<IJournalEntryRepository, JournalEntryRepository>();
		services.AddScoped<IInvoiceNumberGenerator, InvoiceNumberGenerator>();
		services.AddScoped<IAccountingQueries, AccountingQueries>();

		services.AddRabbitMqMessaging(configuration);

		services.AddIntegrationEventConsumer<OrderConfirmedV1, OrderConfirmedHandler>(
			"accounting.order-confirmed");

		return services;
	}
}
