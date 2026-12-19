using Microsoft.EntityFrameworkCore;

namespace Ordering.Infrastructure.Persistence;

internal static class OrderingDbContextOptions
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
					OrderingDbContext.Schema))
			.UseSnakeCaseNamingConvention();
	}
}
