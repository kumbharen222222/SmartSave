using Accounts.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Accounts.Api.Data;

public sealed class AccountsDb(DbContextOptions<AccountsDb> options) : DbContext(options)
{
    public DbSet<Account> Accounts => Set<Account>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Account>().HasIndex(account => account.AccountNumber).IsUnique();
        modelBuilder.Entity<Account>().HasIndex(account => account.UserId).IsUnique();
    }
}
