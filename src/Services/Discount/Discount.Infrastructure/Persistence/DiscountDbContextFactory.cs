using Microsoft.EntityFrameworkCore.Design;
using Microsoft.EntityFrameworkCore;

namespace Discount.Infrastructure.Persistence;

internal sealed class DiscountDbContextFactory : IDesignTimeDbContextFactory<DiscountDbContext>
{
	private const string DefaultConnectionString =
		"Host=localhost;Port=5432;Database=discount_db;Username=postgres;Password=postgres";

	public DiscountDbContext CreateDbContext(string[] args)
	{
		var connectionString = Environment.GetEnvironmentVariable("DISCOUNT_DB_CONNECTION")
			?? DefaultConnectionString;

		var builder = new DbContextOptionsBuilder<DiscountDbContext>();

		DiscountDbContextOptions.Configure(
			builder,
			connectionString);

		return new DiscountDbContext(builder.Options);
	}
}
