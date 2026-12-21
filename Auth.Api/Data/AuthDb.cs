using Auth.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Auth.Api.Data;

public sealed class AuthDb(DbContextOptions<AuthDb> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>().HasIndex(user => user.Email).IsUnique();
        modelBuilder.Entity<User>().Property(user => user.Email).HasMaxLength(320);
        modelBuilder.Entity<User>().Property(user => user.Name).HasMaxLength(120);
        modelBuilder.Entity<User>().Property(user => user.Role).HasMaxLength(20);
    }
}
