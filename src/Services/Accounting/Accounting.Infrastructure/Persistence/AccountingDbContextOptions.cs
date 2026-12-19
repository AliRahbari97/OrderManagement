using Microsoft.EntityFrameworkCore;

namespace Accounting.Infrastructure.Persistence;

internal static class AccountingDbContextOptions
{
	public static DbContextOptionsBuilder Configure(
		DbContextOptionsBuilder builder,
		string connectionString)
	{
		return builder
			.UseNpgsql(
				connectionString,
				npgsql => npgsql.MigrationsHistoryTable(
					"__ef_migrations_history",
					AccountingDbContext.Schema))
			.UseSnakeCaseNamingConvention();
	}
}
