using Accounting.Domain.Entities.Invoices;
using Accounting.Domain.Entities.Journal;
using Microsoft.EntityFrameworkCore;

namespace Accounting.Infrastructure.Persistence;

public sealed class AccountingDbContext : DbContext
{
	public const string Schema = "accounting";

	public AccountingDbContext(DbContextOptions<AccountingDbContext> options)
		: base(options)
	{
	}

	public DbSet<Invoice> Invoices => Set<Invoice>();

	public DbSet<JournalEntry> JournalEntries => Set<JournalEntry>();

	protected override void OnModelCreating(ModelBuilder modelBuilder)
	{
		modelBuilder.HasDefaultSchema(Schema);

		modelBuilder.ApplyConfigurationsFromAssembly(typeof(AccountingDbContext).Assembly);
	}
}
