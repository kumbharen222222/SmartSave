using Microsoft.EntityFrameworkCore;

namespace Transactions.Api.Models;

public sealed class Transaction
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string AccountNumber { get; set; } = "";
    public string Type { get; set; } = "";
    [Precision(18, 2)] public decimal Amount { get; set; }
    [Precision(18, 2)] public decimal BalanceAfter { get; set; }
    public string Note { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public sealed record MoneyRequest(decimal Amount, string? Note);
public sealed record TransferRequest(string ToAccountNumber, decimal Amount, string? Note);
public sealed record SystemMoveRequest(int UserId, string Direction, decimal Amount, string Type, string Note);
