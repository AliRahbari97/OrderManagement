using Microsoft.EntityFrameworkCore.Design;
using Microsoft.EntityFrameworkCore;

namespace Accounting.Infrastructure.Persistence;

internal sealed class AccountingDbContextFactory : IDesignTimeDbContextFactory<AccountingDbContext>
{
	private const string DefaultConnectionString =
		"Host=localhost;Port=5432;Database=accounting_db;Username=postgres;Password=postgres";

	public AccountingDbContext CreateDbContext(string[] args)
	{
		var connectionString = Environment.GetEnvironmentVariable("ACCOUNTING_DB_CONNECTION")
			?? DefaultConnectionString;

		var builder = new DbContextOptionsBuilder<AccountingDbContext>();

		AccountingDbContextOptions.Configure(
			builder,
			connectionString);

		return new AccountingDbContext(builder.Options);
	}
}
