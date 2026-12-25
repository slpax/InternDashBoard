using System.Security.Claims;
using InternDashBoard.Api.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InternDashBoard.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class NotificationsController : ControllerBase
{
    private readonly InternDashBoardContext _context;

    public NotificationsController(InternDashBoardContext context)
    {
        _context = context;
    }

    [HttpGet("me")]
    public async System.Threading.Tasks.Task<IActionResult> GetMyNotifications()
    {
        var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!int.TryParse(userIdValue, out var userId))
            return Unauthorized();

        var notifications = await _context.NotificationRecipients
            .AsNoTracking()
            .Where(r => r.UserId == userId)
            .OrderByDescending(r => r.Notification.CreatedAt)
            .Select(r => new
            {
                r.NotificationId,
                r.Notification.NotificationType,
                r.Notification.Title,
                r.Notification.Body,
                r.Notification.RelatedEntityType,
                r.Notification.RelatedEntityId,
                r.Notification.CreatedAt,
                r.ReadAt,
                IsRead = r.ReadAt != null
            })
            .ToListAsync();

        return Ok(notifications);
    }

    [HttpPut("{id:int}/read")]
    public async System.Threading.Tasks.Task<IActionResult> MarkAsRead(int id)
    {
        var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!int.TryParse(userIdValue, out var userId))
            return Unauthorized();

        var recipient = await _context.NotificationRecipients
            .FirstOrDefaultAsync(r =>
                r.NotificationId == id &&
                r.UserId == userId);

        if (recipient == null)
            return NotFound(new { message = "Notification not found." });

        recipient.ReadAt =
            recipient.ReadAt ??
            DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return Ok(new
        {
            recipient.NotificationId,
            recipient.ReadAt,
            IsRead = true
        });
    }
}
