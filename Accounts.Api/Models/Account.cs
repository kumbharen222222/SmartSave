using Microsoft.EntityFrameworkCore;

namespace Accounts.Api.Models;

public sealed class Account
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string AccountNumber { get; set; } = "";
    public string HolderName { get; set; } = "";
    [Precision(18, 2)] public decimal Balance { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public sealed record AmountRequest(decimal Amount);
