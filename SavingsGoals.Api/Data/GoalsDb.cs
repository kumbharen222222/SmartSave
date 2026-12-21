using Microsoft.EntityFrameworkCore;
using SavingsGoals.Api.Models;

namespace SavingsGoals.Api.Data;

public sealed class GoalsDb(DbContextOptions<GoalsDb> options) : DbContext(options)
{
    public DbSet<SavingsGoal> SavingsGoals => Set<SavingsGoal>();
}
