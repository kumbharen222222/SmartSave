using Loans.Api.Clients;
using Loans.Api.Data;
using Loans.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartSave.Shared;

namespace Loans.Api.Controllers;

[ApiController]
[Route("api/loans")]
[Authorize]
public sealed class LoansController(
    LoansDb db,
    TransactionsClient transactions,
    NotificationsClient alerts) : ControllerBase
{
    [HttpPost]
    [Authorize(Roles = "Customer")]
    public async Task<IActionResult> Apply(ApplyLoanRequest request, CancellationToken cancellationToken)
    {
        if (request.Amount is < 1000 or > 500000)
            return BadRequest("Amount must be ₹1,000 to ₹5,00,000.");
        if (request.Months is < 3 or > 60)
            return BadRequest("Months must be 3 to 60.");
        if (string.IsNullOrWhiteSpace(request.Purpose))
            return BadRequest("A loan purpose is required.");

        if (request.DocumentTypes is null || request.DocumentTypes.Count == 0 ||
            request.DocumentTypes.Any(string.IsNullOrWhiteSpace))
            return BadRequest("Select at least one document from the checklist.");

        var providedTypes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var requestedType in request.DocumentTypes)
        {
            var documentType = LoanDocumentTypes.All.FirstOrDefault(
                type => string.Equals(type, requestedType.Trim(), StringComparison.OrdinalIgnoreCase));
            if (documentType is null)
                return BadRequest($"Unknown document type: {requestedType}.");
            if (!providedTypes.Add(documentType))
                return BadRequest($"Document type selected more than once: {documentType}.");
        }

        var loan = new Loan
        {
            UserId = User.UserId(),
            CustomerName = User.Identity?.Name ?? "",
            Amount = request.Amount,
            Months = request.Months,
            Purpose = request.Purpose.Trim(),
            Emi = Loan.CalcEmi(request.Amount, request.Months),
            Documents = LoanDocumentTypes.All.Select(documentType => new LoanDocument
            {
                DocumentType = documentType,
                IsProvided = providedTypes.Contains(documentType)
            }).ToList()
        };
        db.Loans.Add(loan);
        await db.SaveChangesAsync(cancellationToken);
        return Ok(ToResponse(loan));
    }

    [HttpGet("my")]
    [Authorize(Roles = "Customer")]
    public async Task<IActionResult> My(CancellationToken cancellationToken)
    {
        var loans = await db.Loans
            .Include(loan => loan.Documents)
            .Include(loan => loan.Rejection)
            .Where(loan => loan.UserId == User.UserId())
            .OrderByDescending(loan => loan.Id).ToListAsync(cancellationToken);
        return Ok(loans.Select(ToResponse));
    }

    [HttpGet]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> All(string? status, CancellationToken cancellationToken)
    {
        var query = db.Loans
            .Include(loan => loan.Documents)
            .Include(loan => loan.Rejection)
            .AsQueryable();
        if (!string.IsNullOrWhiteSpace(status))
            query = query.Where(loan => loan.Status == status);
        var loans = await query.OrderByDescending(loan => loan.Id).ToListAsync(cancellationToken);
        return Ok(loans.Select(ToResponse));
    }

    [HttpPost("{id:int}/approve")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Approve(int id, CancellationToken cancellationToken)
    {
        var loan = await db.Loans
            .Include(item => item.Documents)
            .Include(item => item.Rejection)
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (loan is null) return NotFound("Loan not found.");
        if (loan.Status != "Pending") return BadRequest("Only a Pending loan can be approved.");

        var error = await transactions.MoveAsync(
            loan.UserId, "credit", loan.Amount, "LoanCredit",
            $"Loan #{loan.Id} ({loan.Purpose})", cancellationToken);
        if (error is not null) return BadRequest(error);

        loan.Status = "Approved";
        await db.SaveChangesAsync(cancellationToken);
        await alerts.SendAsync(loan.UserId,
            $"🎉 Loan #{loan.Id} approved! EMI ₹{loan.Emi:N2} for {loan.Months} months.",
            cancellationToken);
        return Ok(ToResponse(loan));
    }

    [HttpPost("{id:int}/reject")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Reject(
        int id,
        RejectLoanRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Reason) || request.Reason.Trim().Length > 1000)
            return BadRequest("A rejection reason of 1 to 1000 characters is required.");

        var loan = await db.Loans
            .Include(item => item.Documents)
            .Include(item => item.Rejection)
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (loan is null) return NotFound("Loan not found.");
        if (loan.Status != "Pending") return BadRequest("Only a Pending loan can be rejected.");

        loan.Status = "Rejected";
        loan.Rejection = new LoanRejection { Reason = request.Reason.Trim() };
        await db.SaveChangesAsync(cancellationToken);
        await alerts.SendAsync(loan.UserId,
            $"Loan #{loan.Id} for ₹{loan.Amount:N2} was rejected: {loan.Rejection.Reason}",
            cancellationToken);
        return Ok(ToResponse(loan));
    }

    [HttpPost("payoff")]
    [Authorize(Roles = "Customer")]
    public async Task<IActionResult> Payoff(CancellationToken cancellationToken)
    {
        var userId = User.UserId();
        var approvedLoans = await db.Loans
            .Where(loan => loan.UserId == userId && loan.Status == "Approved")
            .ToListAsync(cancellationToken);
        if (approvedLoans.Count == 0)
            return BadRequest("There are no approved loans to pay off.");

        var amount = approvedLoans.Sum(loan => loan.Amount);
        var description = $"Full principal payoff for {approvedLoans.Count} loan(s)";
        var error = await transactions.MoveAsync(
            userId, "debit", amount, "LoanPayoff", description, cancellationToken);
        if (error is not null) return BadRequest(error);

        foreach (var loan in approvedLoans)
            loan.Status = "Paid";
        await db.SaveChangesAsync(cancellationToken);

        var paidAt = DateTime.UtcNow;
        await alerts.SendAsync(
            userId,
            $"All {approvedLoans.Count} approved loan(s) were paid off. Total principal paid: ₹{amount:N2}.",
            cancellationToken);
        return Ok(new LoanPayoffResponse(approvedLoans.Count, amount, paidAt));
    }

    private static LoanResponse ToResponse(Loan loan) =>
        new(
            loan.Id,
            loan.UserId,
            loan.CustomerName,
            loan.Amount,
            loan.Months,
            loan.Purpose,
            loan.Emi,
            loan.Status,
            loan.CreatedAt,
            loan.Documents
                .OrderBy(document => document.DocumentType)
                .Select(document => new LoanDocumentResponse(document.DocumentType, document.IsProvided))
                .ToArray(),
            loan.Rejection?.Reason);
}
