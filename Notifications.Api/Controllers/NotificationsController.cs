using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Notifications.Api.Data;
using Notifications.Api.Models;
using SmartSave.Shared;

namespace Notifications.Api.Controllers;

[ApiController]
[Route("api/notifications")]
[Authorize]
public sealed class NotificationsController(NotificationsDb db) : ControllerBase
{
    [HttpPost]
    [Authorize(Roles = "Service")]
    public async Task<IActionResult> Send(SendRequest request, CancellationToken cancellationToken)
    {
        if (request.UserId <= 0 || string.IsNullOrWhiteSpace(request.Message))
            return BadRequest("A valid user and message are required.");

        var notification = new Notification { UserId = request.UserId, Message = request.Message.Trim() };
        db.Notifications.Add(notification);
        await db.SaveChangesAsync(cancellationToken);
        return Ok(notification);
    }

    [HttpGet("my")]
    [Authorize(Roles = "Customer")]
    public async Task<IActionResult> My(CancellationToken cancellationToken) =>
        Ok(await db.Notifications.Where(item => item.UserId == User.UserId())
            .OrderByDescending(item => item.Id).Take(50).ToListAsync(cancellationToken));

    [HttpPut("read-all")]
    [Authorize(Roles = "Customer")]
    public async Task<IActionResult> ReadAll(CancellationToken cancellationToken)
    {
        await db.Notifications
            .Where(item => item.UserId == User.UserId() && !item.IsRead)
            .ExecuteUpdateAsync(setters => setters.SetProperty(item => item.IsRead, true), cancellationToken);
        return NoContent();
    }
}
