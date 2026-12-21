using Loans.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Loans.Api.Data;

public sealed class LoansDb(DbContextOptions<LoansDb> options) : DbContext(options)
{
    public DbSet<Loan> Loans => Set<Loan>();
    public DbSet<LoanDocument> LoanDocuments => Set<LoanDocument>();
    public DbSet<LoanRejection> LoanRejections => Set<LoanRejection>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<LoanDocument>()
            .Property(document => document.DocumentType)
            .HasMaxLength(100);
        modelBuilder.Entity<LoanDocument>()
            .HasOne(document => document.Loan)
            .WithMany(loan => loan.Documents)
            .HasForeignKey(document => document.LoanId)
            .OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<LoanDocument>()
            .HasIndex(document => document.LoanId);

        modelBuilder.Entity<LoanRejection>()
            .HasKey(rejection => rejection.LoanId);
        modelBuilder.Entity<LoanRejection>()
            .Property(rejection => rejection.Reason)
            .HasMaxLength(1000);
        modelBuilder.Entity<LoanRejection>()
            .HasOne(rejection => rejection.Loan)
            .WithOne(loan => loan.Rejection)
            .HasForeignKey<LoanRejection>(rejection => rejection.LoanId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
