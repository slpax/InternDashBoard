using System.ComponentModel.DataAnnotations;
using InternDashBoard.Api.Data;
using InternDashBoard.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace InternDashBoard.Api.Features.Email;

public sealed class EmailQueue : IEmailQueue
{
    private readonly InternDashBoardContext _context;
    private readonly EmailOptions _options;

    private static readonly EmailAddressAttribute
        EmailValidator = new();

    public EmailQueue(
        InternDashBoardContext context,
        IOptions<EmailOptions> options)
    {
        _context = context;
        _options = options.Value;
    }

    public async System.Threading.Tasks.Task
        QueueTaskAssignedAsync(
            int taskId,
            int assignedUserId,
            CancellationToken cancellationToken = default)
    {
        if (!_options.Enabled)
            return;

        var task = await _context.Tasks
            .AsNoTracking()
            .FirstOrDefaultAsync(
                item => item.TaskId == taskId,
                cancellationToken);

        if (task == null)
            return;

        var user = await _context.Users
            .AsNoTracking()
            .Where(item =>
                item.UserId == assignedUserId &&
                item.IsActive)
            .Select(item => new
            {
                item.UserId,
                item.FullName,
                item.Email
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (user == null ||
            !EmailValidator.IsValid(user.Email))
        {
            return;
        }

        var deduplicationKey =
            $"TaskAssigned:{task.TaskId}:{user.UserId}";

        var alreadyQueued =
            await _context.EmailOutboxes
                .AsNoTracking()
                .AnyAsync(
                    item =>
                        item.DeduplicationKey ==
                        deduplicationKey,
                    cancellationToken);

        if (alreadyQueued)
            return;

        var content = EmailTemplates.TaskAssigned(
            user.FullName,
            task.Title,
            task.Description,
            task.DueDate?.ToString("yyyy-MM-dd"),
            _options.DashboardBaseUrl);

        _context.EmailOutboxes.Add(
            new EmailOutbox
            {
                RecipientUserId = user.UserId,
                ToEmail = user.Email,
                Subject = content.Subject,
                HtmlBody = content.HtmlBody,
                EventType = "TaskAssigned",
                EntityId = task.TaskId,
                DeduplicationKey =
                    deduplicationKey,
                Status = "Pending",
                Attempts = 0,
                NextAttemptAt = DateTime.UtcNow,
                CreatedAt = DateTime.UtcNow
            });

        await _context.SaveChangesAsync(
            cancellationToken);
    }

    public async System.Threading.Tasks.Task
        QueueAnnouncementAsync(
            int announcementId,
            CancellationToken cancellationToken = default)
    {
        if (!_options.Enabled)
            return;

        var announcement =
            await _context.Announcements
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    item =>
                        item.AnnouncementId ==
                        announcementId &&
                        item.IsPublished,
                    cancellationToken);

        if (announcement == null)
            return;

        var usersQuery = _context.Users
            .AsNoTracking()
            .Where(user => user.IsActive);

        if (announcement.DepartmentId.HasValue)
        {
            var departmentId =
                announcement.DepartmentId.Value;

            usersQuery = usersQuery.Where(user =>
                user.DepartmentId == departmentId);
        }

        var recipients = await usersQuery
            .Select(user => new
            {
                user.UserId,
                user.FullName,
                user.Email
            })
            .ToListAsync(cancellationToken);

        recipients = recipients
            .Where(user =>
                EmailValidator.IsValid(user.Email))
            .ToList();

        if (recipients.Count == 0)
            return;

        var keys = recipients
            .Select(user =>
                $"AnnouncementPublished:" +
                $"{announcement.AnnouncementId}:" +
                $"{user.UserId}")
            .ToList();

        var existingKeys =
            await _context.EmailOutboxes
                .AsNoTracking()
                .Where(item =>
                    keys.Contains(
                        item.DeduplicationKey))
                .Select(item =>
                    item.DeduplicationKey)
                .ToListAsync(cancellationToken);

        var existingKeySet =
            existingKeys.ToHashSet(
                StringComparer.Ordinal);

        foreach (var recipient in recipients)
        {
            var key =
                $"AnnouncementPublished:" +
                $"{announcement.AnnouncementId}:" +
                $"{recipient.UserId}";

            if (existingKeySet.Contains(key))
                continue;

            var content =
                EmailTemplates
                    .AnnouncementPublished(
                        recipient.FullName,
                        announcement.Title,
                        announcement.Body,
                        announcement.ExpiresAt,
                        _options.DashboardBaseUrl);

            _context.EmailOutboxes.Add(
                new EmailOutbox
                {
                    RecipientUserId =
                        recipient.UserId,

                    ToEmail = recipient.Email,
                    Subject = content.Subject,
                    HtmlBody = content.HtmlBody,

                    EventType =
                        "AnnouncementPublished",

                    EntityId =
                        announcement.AnnouncementId,

                    DeduplicationKey = key,
                    Status = "Pending",
                    Attempts = 0,
                    NextAttemptAt =
                        DateTime.UtcNow,
                    CreatedAt =
                        DateTime.UtcNow
                });
        }

        await _context.SaveChangesAsync(
            cancellationToken);
    }
}