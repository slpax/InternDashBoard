using System.Security.Claims;
using InternDashBoard.Api.Data;
using InternDashBoard.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InternDashBoard.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class AnnouncementsController : ControllerBase
{
    private readonly InternDashBoardContext _context;

    public AnnouncementsController(InternDashBoardContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async System.Threading.Tasks.Task<IActionResult> GetAnnouncements()
    {
        var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!int.TryParse(userIdValue, out var userId))
            return Unauthorized();

        var user = await _context.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.UserId == userId);

        if (user == null)
            return Unauthorized();

        var now = DateTime.UtcNow;

        var announcements = await _context.Announcements
            .AsNoTracking()
            .Where(a =>
                a.IsPublished &&
                (!a.ExpiresAt.HasValue || a.ExpiresAt > now) &&
                (
                    a.DepartmentId == null ||
                    a.DepartmentId == user.DepartmentId
                ))
            .OrderByDescending(a => a.PublishedAt)
            .Select(a => new
            {
                a.AnnouncementId,
                a.Title,
                a.Body,
                a.DepartmentId,
                DepartmentName = a.Department != null
                    ? a.Department.DepartmentName
                    : null,
                a.CreatedByUserId,
                CreatedBy = a.CreatedByUser.FullName,
                a.PublishedAt,
                a.ExpiresAt,
                a.CreatedAt
            })
            .ToListAsync();

        return Ok(announcements);
    }

    [Authorize(Roles = "Manager,Admin")]
    [HttpGet("manage")]
    public async System.Threading.Tasks.Task<IActionResult> GetAllAnnouncements()
    {
        var announcements = await _context.Announcements
            .AsNoTracking()
            .OrderByDescending(a => a.CreatedAt)
            .Select(a => new
            {
                a.AnnouncementId,
                a.Title,
                a.Body,
                a.DepartmentId,
                DepartmentName = a.Department != null
                    ? a.Department.DepartmentName
                    : null,
                a.CreatedByUserId,
                CreatedBy = a.CreatedByUser.FullName,
                a.IsPublished,
                a.PublishedAt,
                a.ExpiresAt,
                a.CreatedAt,
                a.UpdatedAt
            })
            .ToListAsync();

        return Ok(announcements);
    }

    [Authorize(Roles = "Manager,Admin")]
    [HttpPost]
    public async System.Threading.Tasks.Task<IActionResult> CreateAnnouncement(
        CreateAnnouncementRequest request)
    {
        var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!int.TryParse(userIdValue, out var createdByUserId))
            return Unauthorized();

        if (string.IsNullOrWhiteSpace(request.Title))
            return BadRequest(new { message = "Title is required." });

        if (string.IsNullOrWhiteSpace(request.Body))
            return BadRequest(new { message = "Announcement body is required." });

        if (request.DepartmentId.HasValue)
        {
            var departmentExists = await _context.Departments
                .AnyAsync(d => d.DepartmentId == request.DepartmentId.Value);

            if (!departmentExists)
                return BadRequest(new { message = "Department does not exist." });
        }

        if (request.ExpiresAt.HasValue &&
            request.ExpiresAt <= DateTime.UtcNow)
        {
            return BadRequest(new
            {
                message = "Expiration date must be in the future."
            });
        }

        var now = DateTime.UtcNow;

        var announcement = new Announcement
        {
            Title = request.Title.Trim(),
            Body = request.Body.Trim(),
            CreatedByUserId = createdByUserId,
            DepartmentId = request.DepartmentId,
            IsPublished = request.PublishNow,
            PublishedAt = request.PublishNow ? now : null,
            ExpiresAt = request.ExpiresAt,
            CreatedAt = now,
            UpdatedAt = now
        };

        _context.Announcements.Add(announcement);

        await _context.SaveChangesAsync();

        if (request.PublishNow)
        {
            await CreateNotificationAsync(
                announcement,
                createdByUserId);
        }

        return Ok(new
        {
            announcement.AnnouncementId,
            announcement.Title,
            announcement.DepartmentId,
            announcement.IsPublished,
            announcement.PublishedAt,
            announcement.ExpiresAt
        });
    }

    [Authorize(Roles = "Manager,Admin")]
    [HttpPut("{id:int}")]
    public async System.Threading.Tasks.Task<IActionResult> UpdateAnnouncement(
        int id,
        UpdateAnnouncementRequest request)
    {
        var announcement = await _context.Announcements
            .FirstOrDefaultAsync(a => a.AnnouncementId == id);

        if (announcement == null)
            return NotFound(new { message = "Announcement not found." });

        if (string.IsNullOrWhiteSpace(request.Title))
            return BadRequest(new { message = "Title is required." });

        if (string.IsNullOrWhiteSpace(request.Body))
            return BadRequest(new { message = "Announcement body is required." });

        if (request.DepartmentId.HasValue)
        {
            var departmentExists = await _context.Departments
                .AnyAsync(d => d.DepartmentId == request.DepartmentId.Value);

            if (!departmentExists)
                return BadRequest(new { message = "Department does not exist." });
        }

        announcement.Title = request.Title.Trim();
        announcement.Body = request.Body.Trim();
        announcement.DepartmentId = request.DepartmentId;
        announcement.ExpiresAt = request.ExpiresAt;
        announcement.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return Ok(new
        {
            announcement.AnnouncementId,
            announcement.Title,
            announcement.DepartmentId,
            announcement.IsPublished,
            announcement.PublishedAt,
            announcement.ExpiresAt
        });
    }

    [Authorize(Roles = "Manager,Admin")]
    [HttpPut("{id:int}/publish")]
    public async System.Threading.Tasks.Task<IActionResult> PublishAnnouncement(int id)
    {
        var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!int.TryParse(userIdValue, out var userId))
            return Unauthorized();

        var announcement = await _context.Announcements
            .FirstOrDefaultAsync(a => a.AnnouncementId == id);

        if (announcement == null)
            return NotFound(new { message = "Announcement not found." });

        if (announcement.IsPublished)
            return BadRequest(new { message = "Announcement is already published." });

        announcement.IsPublished = true;
        announcement.PublishedAt = DateTime.UtcNow;
        announcement.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        await CreateNotificationAsync(
            announcement,
            userId);

        return Ok(new
        {
            announcement.AnnouncementId,
            announcement.Title,
            announcement.IsPublished,
            announcement.PublishedAt
        });
    }

    [Authorize(Roles = "Manager,Admin")]
[HttpDelete("{id:int}")]
public async System.Threading.Tasks.Task<IActionResult> DeleteAnnouncement(
    int id)
{
    var announcement = await _context.Announcements
        .FirstOrDefaultAsync(item =>
            item.AnnouncementId == id);

    if (announcement == null)
    {
        return NotFound(new
        {
            message = "Announcement not found."
        });
    }

    _context.Announcements.Remove(announcement);
    await _context.SaveChangesAsync(); 

    return Ok(new
    {
        message = "Announcement deleted successfully."
    });
}


    private async System.Threading.Tasks.Task CreateNotificationAsync(
        Announcement announcement,
        int createdByUserId)
    {
        var notification = new Notification
        {
            NotificationType = "Announcement",
            Title = announcement.Title,
            Body = announcement.Body,
            CreatedByUserId = createdByUserId,
            RelatedEntityType = "Announcement",
            RelatedEntityId = announcement.AnnouncementId,
            CreatedAt = DateTime.UtcNow
        };

        _context.Notifications.Add(notification);

        await _context.SaveChangesAsync();

        var usersQuery = _context.Users
            .AsNoTracking()
            .Where(u => u.IsActive);

        if (announcement.DepartmentId.HasValue)
        {
            usersQuery = usersQuery.Where(u =>
                u.DepartmentId == announcement.DepartmentId.Value);
        }

        var userIds = await usersQuery
            .Select(u => u.UserId)
            .ToListAsync();

        foreach (var targetUserId in userIds)
        {
            var recipient = new NotificationRecipient
            {
                NotificationId = notification.NotificationId,
                UserId = targetUserId,
                ReadAt = null
            };

            _context.NotificationRecipients.Add(recipient);
        }

        await _context.SaveChangesAsync();
    }
}
