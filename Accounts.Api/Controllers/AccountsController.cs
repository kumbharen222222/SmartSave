using Accounts.Api.Data;
using Accounts.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartSave.Shared;

namespace Accounts.Api.Controllers;

[ApiController]
[Route("api/accounts")]
[Authorize]
public sealed class AccountsController(AccountsDb db) : ControllerBase
{
    [HttpPost("open")]
    [Authorize(Roles = "Customer")]
    public async Task<IActionResult> Open(CancellationToken cancellationToken)
    {
        var userId = User.UserId();
        if (await db.Accounts.AnyAsync(account => account.UserId == userId, cancellationToken))
            return Conflict("You already have an account.");

        var account = new Account
        {
            UserId = userId,
            HolderName = User.Identity?.Name ?? "",
            AccountNumber = $"SS{Random.Shared.Next(10_000_000, 100_000_000)}"
        };
        db.Accounts.Add(account);
        await db.SaveChangesAsync(cancellationToken);
        return Ok(account);
    }

    [HttpGet("my")]
    [Authorize(Roles = "Customer")]
    public async Task<IActionResult> My(CancellationToken cancellationToken)
    {
        var account = await db.Accounts.FirstOrDefaultAsync(
            item => item.UserId == User.UserId(), cancellationToken);
        return account is null ? NotFound("No account yet.") : Ok(account);
    }

    [HttpGet]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> All(CancellationToken cancellationToken) =>
        Ok(await db.Accounts.OrderByDescending(account => account.Balance).ToListAsync(cancellationToken));

    [HttpGet("by-user/{userId:int}")]
    [Authorize(Roles = "Service")]
    public async Task<IActionResult> ByUser(int userId, CancellationToken cancellationToken)
    {
        var account = await db.Accounts.FirstOrDefaultAsync(item => item.UserId == userId, cancellationToken);
        return account is null ? NotFound("This customer has no account yet.") : Ok(account);
    }

    [HttpGet("by-number/{number}")]
    [Authorize(Roles = "Service")]
    public async Task<IActionResult> ByNumber(string number, CancellationToken cancellationToken)
    {
        var account = await db.Accounts.FirstOrDefaultAsync(
            item => item.AccountNumber == number, cancellationToken);
        return account is null ? NotFound("No account with this number.") : Ok(account);
    }

    [HttpPost("{number}/credit")]
    [Authorize(Roles = "Service")]
    public Task<IActionResult> Credit(string number, AmountRequest request, CancellationToken cancellationToken) =>
        Change(number, request.Amount, cancellationToken);

    [HttpPost("{number}/debit")]
    [Authorize(Roles = "Service")]
    public Task<IActionResult> Debit(string number, AmountRequest request, CancellationToken cancellationToken) =>
        Change(number, -request.Amount, cancellationToken);

    private async Task<IActionResult> Change(string number, decimal change, CancellationToken cancellationToken)
    {
        if (change == 0) return BadRequest("Amount must be more than 0.");
        var account = await db.Accounts.FirstOrDefaultAsync(
            item => item.AccountNumber == number, cancellationToken);
        if (account is null) return NotFound("No account with this number.");
        if (account.Balance + change < 0) return BadRequest("Not enough balance.");

        account.Balance += change;
        await db.SaveChangesAsync(cancellationToken);
        return Ok(account);
    }
}
