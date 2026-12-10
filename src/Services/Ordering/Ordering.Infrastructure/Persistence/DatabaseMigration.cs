using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Ordering.Infrastructure.Persistence;

public static class DatabaseMigration
{
	public static async Task MigrateOrderingDatabaseAsync(
		this IServiceProvider services,
		CancellationToken cancellationToken = default)
	{
		await using var scope = services.CreateAsyncScope();

		var dbContext = scope.ServiceProvider.GetRequiredService<OrderingDbContext>();

		await dbContext.Database.MigrateAsync(cancellationToken);
	}
}
