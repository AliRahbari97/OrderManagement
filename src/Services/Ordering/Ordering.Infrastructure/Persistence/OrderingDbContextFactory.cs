using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Ordering.Infrastructure.Persistence;

internal sealed class OrderingDbContextFactory : IDesignTimeDbContextFactory<OrderingDbContext>
{
	private const string DefaultConnectionString =
		"Host=localhost;Port=5432;Database=ordering_db;Username=postgres;Password=postgres";

	public OrderingDbContext CreateDbContext(string[] args)
	{
		var connectionString = Environment.GetEnvironmentVariable("ORDERING_DB_CONNECTION")
			?? DefaultConnectionString;

		var builder = new DbContextOptionsBuilder<OrderingDbContext>();

		OrderingDbContextOptions.Configure(
			builder,
			connectionString);

		return new OrderingDbContext(builder.Options);
	}
}
