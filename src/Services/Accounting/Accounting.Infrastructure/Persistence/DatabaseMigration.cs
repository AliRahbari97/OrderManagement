using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Accounting.Infrastructure.Persistence;

public static class DatabaseMigration
{
	public static async Task MigrateAccountingDatabaseAsync(
		this IServiceProvider services,
		CancellationToken cancellationToken = default)
	{
		await using var scope = services.CreateAsyncScope();

		var dbContext = scope.ServiceProvider.GetRequiredService<AccountingDbContext>();

		await dbContext.Database.MigrateAsync(cancellationToken);
	}
}
