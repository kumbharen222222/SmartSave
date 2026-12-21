using Microsoft.EntityFrameworkCore;

namespace Loans.Api.Models;

public sealed class Loan
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string CustomerName { get; set; } = "";
    [Precision(18, 2)] public decimal Amount { get; set; }
    public int Months { get; set; }
    public string Purpose { get; set; } = "";
    [Precision(18, 2)] public decimal Emi { get; set; }
    public string Status { get; set; } = "Pending";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public ICollection<LoanDocument> Documents { get; set; } = new List<LoanDocument>();
    public LoanRejection? Rejection { get; set; }

    public const decimal YearlyRate = 0.10m;
    public static decimal CalcEmi(decimal amount, int months) =>
        Math.Round((amount + amount * YearlyRate * months / 12) / months, 2);
}

public sealed class LoanDocument
{
    public int Id { get; set; }
    public int LoanId { get; set; }
    public string DocumentType { get; set; } = "";
    public bool IsProvided { get; set; }
    public Loan Loan { get; set; } = null!;
}

public sealed class LoanRejection
{
    public int LoanId { get; set; }
    public string Reason { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public Loan Loan { get; set; } = null!;
}

public static class LoanDocumentTypes
{
    public static IReadOnlyList<string> All { get; } = Array.AsReadOnly(
        ["ID proof", "Address proof", "Income proof", "Bank statement", "CIBIL report"]);
}

public sealed record ApplyLoanRequest(
    decimal Amount,
    int Months,
    string Purpose,
    IReadOnlyList<string>? DocumentTypes);
public sealed record RejectLoanRequest(string Reason);
public sealed record LoanDocumentResponse(string DocumentType, bool IsProvided);
public sealed record LoanResponse(
    int Id,
    int UserId,
    string CustomerName,
    decimal Amount,
    int Months,
    string Purpose,
    decimal Emi,
    string Status,
    DateTime CreatedAt,
    IReadOnlyList<LoanDocumentResponse> Documents,
    string? RejectionReason);
public sealed record LoanPayoffResponse(int LoansPaid, decimal AmountPaid, DateTime PaidAt);
