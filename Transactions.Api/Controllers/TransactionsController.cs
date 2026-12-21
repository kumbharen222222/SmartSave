using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartSave.Shared;
using Transactions.Api.Clients;
using Transactions.Api.Data;
using Transactions.Api.Models;

namespace Transactions.Api.Controllers;

[ApiController]
[Route("api/transactions")]
[Authorize]
public sealed class TransactionsController(
    TransactionsDb db,
    AccountsClient accounts,
    NotificationsClient alerts) : ControllerBase
{
    [HttpGet("my")]
    [Authorize(Roles = "Customer")]
    public async Task<IActionResult> My(CancellationToken cancellationToken) =>
        Ok(await db.Transactions.Where(item => item.UserId == User.UserId())
            .OrderByDescending(item => item.Id).ToListAsync(cancellationToken));

    [HttpGet]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> All(CancellationToken cancellationToken) =>
        Ok(await db.Transactions.OrderByDescending(item => item.Id)
            .Take(100).ToListAsync(cancellationToken));

    [HttpPost("deposit")]
    [Authorize(Roles = "Customer")]
    public Task<IActionResult> Deposit(MoneyRequest request, CancellationToken cancellationToken) =>
        Result(Move(User.UserId(), "credit", request.Amount, "Deposit",
            request.Note ?? "Cash deposit", cancellationToken));

    [HttpPost("withdraw")]
    [Authorize(Roles = "Customer")]
    public Task<IActionResult> Withdraw(MoneyRequest request, CancellationToken cancellationToken) =>
        Result(Move(User.UserId(), "debit", request.Amount, "Withdraw",
            request.Note ?? "Cash withdrawal", cancellationToken));

    [HttpPost("transfer")]
    [Authorize(Roles = "Customer")]
    public async Task<IActionResult> Transfer(TransferRequest request, CancellationToken cancellationToken)
    {
        if (request.Amount <= 0) return BadRequest("Amount must be more than 0.");
        var destination = await accounts.GetByNumberAsync(
            request.ToAccountNumber.Trim().ToUpperInvariant(), cancellationToken);
        if (destination is null) return NotFound("No account with this number.");

        var senderId = User.UserId();
        if (destination.UserId == senderId)
            return BadRequest("You cannot send money to your own account.");

        var note = string.IsNullOrWhiteSpace(request.Note) ? "Transfer" : request.Note.Trim();
        var (outgoing, debitError) = await Move(senderId, "debit", request.Amount, "TransferOut",
            $"{note} -> {destination.HolderName} ({destination.AccountNumber})", cancellationToken);
        if (debitError is not null) return BadRequest(debitError);

        var (_, creditError) = await Move(destination.UserId, "credit", request.Amount, "TransferIn",
            $"{note} <- {User.Identity?.Name} ({outgoing!.AccountNumber})", cancellationToken);
        if (creditError is not null)
        {
            var (_, refundError) = await Move(senderId, "credit", request.Amount, "Refund",
                "Transfer failed, money returned", cancellationToken);
            if (refundError is not null)
                return StatusCode(503, "Transfer and automatic refund both failed. Contact support.");
            return StatusCode(503, "Transfer failed. Your money was returned.");
        }
        return Ok(outgoing);
    }

    [HttpPost("system")]
    [Authorize(Roles = "Service")]
    public Task<IActionResult> SystemMove(SystemMoveRequest request, CancellationToken cancellationToken) =>
        Result(Move(request.UserId, request.Direction, request.Amount, request.Type, request.Note, cancellationToken));

    private async Task<(Transaction? Transaction, string? Error)> Move(
        int userId, string direction, decimal amount, string type, string note, CancellationToken cancellationToken)
    {
        if (amount <= 0) return (null, "Amount must be more than 0.");
        if (direction is not ("credit" or "debit"))
            return (null, "Direction must be credit or debit.");

        var account = await accounts.GetByUserAsync(userId, cancellationToken);
        if (account is null) return (null, "Open an account first.");

        var (after, error) = await accounts.MoveAsync(
            account.AccountNumber, direction, amount, cancellationToken);
        if (error is not null) return (null, error);
        if (after is null) return (null, "Accounts service returned no account.");

        var transaction = new Transaction
        {
            UserId = userId,
            AccountNumber = account.AccountNumber,
            Type = type,
            Amount = direction == "credit" ? amount : -amount,
            BalanceAfter = after.Balance,
            Note = note
        };
        db.Transactions.Add(transaction);
        await db.SaveChangesAsync(cancellationToken);

        var word = direction == "credit" ? "credited to" : "debited from";
        await alerts.SendAsync(userId,
            $"₹{amount:N2} {word} {account.AccountNumber} ({type}). Balance: ₹{after.Balance:N2}",
            cancellationToken);
        return (transaction, null);
    }

    private async Task<IActionResult> Result(
        Task<(Transaction? Transaction, string? Error)> work)
    {
        var (transaction, error) = await work;
        return error is null ? Ok(transaction) : BadRequest(error);
    }
}
