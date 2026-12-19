using BuildingBlocks.Messaging;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ordering.Infrastructure.Persistence;

namespace Ordering.Infrastructure.Outbox;

internal sealed class OutboxDispatcher : BackgroundService
{
	private readonly IServiceScopeFactory _scopeFactory;
	private readonly IEventBus _eventBus;
	private readonly TimeProvider _timeProvider;
	private readonly OutboxOptions _options;
	private readonly ILogger<OutboxDispatcher> _logger;

	public OutboxDispatcher(
		IServiceScopeFactory scopeFactory,
		IEventBus eventBus,
		TimeProvider timeProvider,
		IOptions<OutboxOptions> options,
		ILogger<OutboxDispatcher> logger)
	{
		_scopeFactory = scopeFactory;
		_eventBus = eventBus;
		_timeProvider = timeProvider;
		_options = options.Value;
		_logger = logger;
	}

	protected override async Task ExecuteAsync(CancellationToken stoppingToken)
	{
		while (!stoppingToken.IsCancellationRequested)
		{
			var publishedFullBatch = false;

			try
			{
				publishedFullBatch = await DispatchBatchAsync(stoppingToken) == _options.BatchSize;
			}
			catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
			{
				return;
			}
			catch (Exception exception)
			{
				_logger.LogError(
					exception,
					"Outbox dispatch failed");
			}

			if (publishedFullBatch)
				continue;

			try
			{
				await Task.Delay(_options.PollingInterval, _timeProvider, stoppingToken);
			}
			catch (OperationCanceledException)
			{
				return;
			}
		}
	}

	private async Task<int> DispatchBatchAsync(CancellationToken cancellationToken)
	{
		await using var scope = _scopeFactory.CreateAsyncScope();

		var dbContext = scope.ServiceProvider.GetRequiredService<OrderingDbContext>();

		await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

		var messages = await dbContext.OutboxMessages
			.FromSql($"""
				SELECT *
				FROM ordering.outbox_messages
				WHERE processed_on_utc IS NULL
				ORDER BY occurred_on_utc
				LIMIT {_options.BatchSize}
				FOR UPDATE SKIP LOCKED
				""")
			.ToListAsync(cancellationToken);

		var published = 0;

		foreach (var message in messages)
		{
			try
			{
				await _eventBus.PublishAsync(
					message.ToOutgoingMessage(),
					cancellationToken);

				message.MarkProcessed(_timeProvider.GetUtcNow().UtcDateTime);
				published++;
			}
			catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
			{
				message.RecordFailure(exception.Message);

				_logger.LogWarning(
					exception,
					"Publishing outbox message {MessageId} ({EventName}) failed on attempt {Attempts}",
					message.Id,
					message.EventName,
					message.Attempts);

				break;
			}
		}

		await dbContext.SaveChangesAsync(cancellationToken);
		await transaction.CommitAsync(cancellationToken);

		if (published > 0)
		{
			_logger.LogInformation(
				"Published {Count} outbox message(s)",
				published);
		}

		return published;
	}
}
