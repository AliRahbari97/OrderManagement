using Microsoft.EntityFrameworkCore;

namespace Discount.Infrastructure.Persistence;

internal static class DiscountDbContextOptions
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
					DiscountDbContext.Schema))
			.UseSnakeCaseNamingConvention();
	}
}
