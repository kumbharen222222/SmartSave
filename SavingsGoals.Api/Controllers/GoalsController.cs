using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SavingsGoals.Api.Clients;
using SavingsGoals.Api.Data;
using SavingsGoals.Api.Models;
using SmartSave.Shared;

namespace SavingsGoals.Api.Controllers;

[ApiController]
[Route("api/goals")]
[Authorize(Roles = "Customer")]
public sealed class GoalsController(GoalsDb db, TransactionsClient transactions) : ControllerBase
{
    [HttpGet("my")]
    public async Task<IActionResult> My(CancellationToken cancellationToken) =>
        Ok(await db.SavingsGoals.Where(goal => goal.UserId == User.UserId())
            .OrderBy(goal => goal.Id).ToListAsync(cancellationToken));

    [HttpPost]
    public async Task<IActionResult> Create(CreateGoalRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Name) ||
            request.TargetAmount <= 0 ||
            request.AutoSaveAmount < 0)
            return BadRequest("Name, a target above 0 and a non-negative auto-save amount are required.");

        var goal = new SavingsGoal
        {
            UserId = User.UserId(),
            Name = request.Name.Trim(),
            Icon = string.IsNullOrWhiteSpace(request.Icon) ? "🎯" : request.Icon.Trim(),
            TargetAmount = request.TargetAmount,
            AutoSaveAmount = request.AutoSaveAmount
        };
        db.SavingsGoals.Add(goal);
        await db.SaveChangesAsync(cancellationToken);
        return Ok(goal);
    }

    [HttpPost("{id:int}/add")]
    public async Task<IActionResult> Add(int id, AddMoneyRequest request, CancellationToken cancellationToken)
    {
        var goal = await FindMine(id, cancellationToken);
        if (goal is null) return NotFound("Goal not found.");

        var error = await Save(goal, request.Amount, cancellationToken);
        return error is null ? Ok(goal) : BadRequest(error);
    }

    [HttpPost("auto-save")]
    public async Task<IActionResult> AutoSave(CancellationToken cancellationToken)
    {
        var goals = await db.SavingsGoals
            .Where(goal => goal.UserId == User.UserId() && goal.AutoSaveAmount > 0)
            .ToListAsync(cancellationToken);
        var results = new List<string>();
        foreach (var goal in goals.Where(goal => !goal.IsCompleted))
        {
            var error = await Save(goal, goal.AutoSaveAmount, cancellationToken);
            results.Add(error is null ? $"{goal.Name}: saved ✔" : $"{goal.Name}: {error}");
        }
        return Ok(results.Count == 0 ? ["No goal needs auto-save."] : results);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Close(int id, CancellationToken cancellationToken)
    {
        var goal = await FindMine(id, cancellationToken);
        if (goal is null) return NotFound("Goal not found.");

        if (goal.SavedAmount > 0)
        {
            var error = await transactions.MoveAsync(
                goal.UserId, "credit", goal.SavedAmount, "GoalReturn",
                $"Goal closed: {goal.Name}", cancellationToken);
            if (error is not null) return BadRequest(error);
        }
        db.SavingsGoals.Remove(goal);
        await db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    private Task<SavingsGoal?> FindMine(int id, CancellationToken cancellationToken) =>
        db.SavingsGoals.FirstOrDefaultAsync(
            goal => goal.Id == id && goal.UserId == User.UserId(), cancellationToken);

    private async Task<string?> Save(
        SavingsGoal goal, decimal amount, CancellationToken cancellationToken)
    {
        if (amount <= 0) return "Amount must be more than 0.";
        if (goal.IsCompleted) return "Goal already completed.";

        amount = Math.Min(amount, goal.TargetAmount - goal.SavedAmount);
        var error = await transactions.MoveAsync(
            goal.UserId, "debit", amount, "GoalSave", $"Saved for {goal.Name}", cancellationToken);
        if (error is not null) return error;

        goal.SavedAmount += amount;
        await db.SaveChangesAsync(cancellationToken);
        return null;
    }
}
