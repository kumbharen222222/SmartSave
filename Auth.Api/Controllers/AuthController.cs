using Auth.Api.Data;
using Auth.Api.Models;
using Auth.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Auth.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(AuthDb db, TokenService tokens) : ControllerBase
{
    private readonly PasswordHasher<User> passwordHasher = new();

    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<ActionResult<LoginResponse>> Register(RegisterRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Name) ||
            string.IsNullOrWhiteSpace(request.Email) ||
            string.IsNullOrWhiteSpace(request.Password) ||
            request.Password.Length < 6)
            return BadRequest("Name, email and a password of 6+ characters are required.");

        var email = request.Email.Trim().ToLowerInvariant();
        if (await db.Users.AnyAsync(user => user.Email == email, cancellationToken))
            return Conflict("This email is already registered.");

        var user = new User
        {
            Name = request.Name.Trim(),
            Email = email,
            Role = "Customer"
        };
        user.PasswordHash = passwordHasher.HashPassword(user, request.Password);
        db.Users.Add(user);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            if (await db.Users.AnyAsync(existing => existing.Email == email, cancellationToken))
                return Conflict("This email is already registered.");
            throw;
        }

        return Ok(ToResponse(user));
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<LoginResponse>> Login(LoginRequest request, CancellationToken cancellationToken)
    {
        var email = request.Email?.Trim().ToLowerInvariant();
        var user = email is null
            ? null
            : await db.Users.FirstOrDefaultAsync(candidate => candidate.Email == email, cancellationToken);
        if (user is null ||
            passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password ?? "") ==
            PasswordVerificationResult.Failed)
            return Unauthorized("Wrong email or password.");

        return Ok(ToResponse(user));
    }

    [HttpGet("users")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Users(CancellationToken cancellationToken) =>
        Ok(await db.Users.OrderBy(user => user.Name)
            .Select(user => new { user.Id, user.Name, user.Email, user.Role, user.CreatedAt })
            .ToListAsync(cancellationToken));

    private LoginResponse ToResponse(User user) =>
        new(tokens.CreateToken(user), user.Id, user.Name, user.Email, user.Role);
}
