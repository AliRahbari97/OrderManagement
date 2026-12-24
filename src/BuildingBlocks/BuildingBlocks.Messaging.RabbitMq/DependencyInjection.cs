using BuildingBlocks.Contracts;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace BuildingBlocks.Messaging.RabbitMq;

public static class DependencyInjection
{
	public static IServiceCollection AddRabbitMqMessaging(
		this IServiceCollection services,
		IConfiguration configuration)
	{
		services.Configure<RabbitMqOptions>(
			configuration.GetSection(RabbitMqOptions.SectionName));

		services.AddSingleton<RabbitMqConnectionProvider>();
		services.AddSingleton<IEventBus, RabbitMqEventBus>();
		services.AddSingleton<IDeadLetterQueues, RabbitMqDeadLetterQueues>();
		services.TryAddScoped<IncomingMessageAccessor>();

		services.AddHealthChecks()
			.AddCheck<RabbitMqHealthCheck>("rabbitmq", timeout: TimeSpan.FromSeconds(5));

		return services;
	}

	public static IServiceCollection AddIntegrationEventConsumer<TEvent, THandler>(
		this IServiceCollection services,
		string queueName)
		where TEvent : IIntegrationEvent
		where THandler : class, IIntegrationEventHandler<TEvent>
	{
		services.AddScoped<IIntegrationEventHandler<TEvent>, THandler>();

		services.Configure<ConsumerQueueOptions>(queues => queues.Queues.Add(queueName));

		services.AddSingleton<IHostedService>(provider =>
			ActivatorUtilities.CreateInstance<RabbitMqConsumer<TEvent>>(
				provider,
				queueName));

		return services;
	}
}
