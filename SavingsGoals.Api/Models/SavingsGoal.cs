using Microsoft.EntityFrameworkCore;

namespace SavingsGoals.Api.Models;

public sealed class SavingsGoal
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string Name { get; set; } = "";
    public string Icon { get; set; } = "🎯";
    [Precision(18, 2)] public decimal TargetAmount { get; set; }
    [Precision(18, 2)] public decimal SavedAmount { get; set; }
    [Precision(18, 2)] public decimal AutoSaveAmount { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public bool IsCompleted => SavedAmount >= TargetAmount;
}

public sealed record CreateGoalRequest(string Name, string? Icon, decimal TargetAmount, decimal AutoSaveAmount);
public sealed record AddMoneyRequest(decimal Amount);
