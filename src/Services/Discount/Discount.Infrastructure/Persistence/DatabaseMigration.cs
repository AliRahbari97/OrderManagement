using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Discount.Infrastructure.Persistence;

public static class DatabaseMigration
{
	public static async Task MigrateDiscountDatabaseAsync(
		this IServiceProvider services,
		CancellationToken cancellationToken = default)
	{
		await using var scope = services.CreateAsyncScope();

		var dbContext = scope.ServiceProvider.GetRequiredService<DiscountDbContext>();

		await dbContext.Database.MigrateAsync(cancellationToken);
	}
}
