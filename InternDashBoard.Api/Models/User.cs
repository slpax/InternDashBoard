using System;
using System.Collections.Generic;

namespace InternDashBoard.Api.Models;

public partial class User
{
    public int UserId { get; set; }

    public string? FileNo { get; set; }

    public string FullName { get; set; } = null!;

    public string Email { get; set; } = null!;

    public string? Phone { get; set; }

    public string? PasswordHash { get; set; }

    public string? BadgeId { get; set; }

    public int? DepartmentId { get; set; }

    public bool IsActive { get; set; }

    public DateTime? LastLoginAt { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public virtual ICollection<AccessRequest> AccessRequestReviewedByUsers { get; set; } = new List<AccessRequest>();

    public virtual ICollection<AccessRequest> AccessRequestUsers { get; set; } = new List<AccessRequest>();

    public virtual ICollection<Announcement> Announcements { get; set; } = new List<Announcement>();

    public virtual ICollection<AuditLog> AuditLogs { get; set; } = new List<AuditLog>();

    public virtual ICollection<CodeReview> CodeReviewInternUsers { get; set; } = new List<CodeReview>();

    public virtual ICollection<CodeReview> CodeReviewReviewerUsers { get; set; } = new List<CodeReview>();

    public virtual ICollection<DailyStandup> DailyStandups { get; set; } = new List<DailyStandup>();

    public virtual Department? Department { get; set; }

    public virtual ICollection<FileAttachment> FileAttachments { get; set; } = new List<FileAttachment>();

    public virtual ICollection<InternProfile> InternProfileMentorUsers { get; set; } = new List<InternProfile>();

    public virtual ICollection<InternProfile> InternProfileSupervisorUsers { get; set; } = new List<InternProfile>();

    public virtual InternProfile? InternProfileUser { get; set; }

    public virtual ICollection<NotificationRecipient> NotificationRecipients { get; set; } = new List<NotificationRecipient>();

    public virtual ICollection<Notification> Notifications { get; set; } = new List<Notification>();

    public virtual ICollection<OnlineAttendance> OnlineAttendances { get; set; } = new List<OnlineAttendance>();

    public virtual ICollection<OnsiteAttendance> OnsiteAttendances { get; set; } = new List<OnsiteAttendance>();

    public virtual ICollection<ProjectArtifact> ProjectArtifacts { get; set; } = new List<ProjectArtifact>();

    public virtual ICollection<ProjectMember> ProjectMembers { get; set; } = new List<ProjectMember>();

    public virtual ICollection<Project> Projects { get; set; } = new List<Project>();

    public virtual ICollection<Task> TaskAssignedToUsers { get; set; } = new List<Task>();

    public virtual ICollection<TaskComment> TaskComments { get; set; } = new List<TaskComment>();

    public virtual ICollection<Task> TaskCreatedByUsers { get; set; } = new List<Task>();

    public virtual ICollection<TaskStatusHistory> TaskStatusHistories { get; set; } = new List<TaskStatusHistory>();

    public virtual ICollection<Ticket> TicketAssignedToUsers { get; set; } = new List<Ticket>();

    public virtual ICollection<TicketAttachment> TicketAttachments { get; set; } = new List<TicketAttachment>();

    public virtual ICollection<TicketComment> TicketComments { get; set; } = new List<TicketComment>();

    public virtual ICollection<Ticket> TicketCreatedByUsers { get; set; } = new List<Ticket>();

    public virtual ICollection<TicketStatusHistory> TicketStatusHistories { get; set; } = new List<TicketStatusHistory>();

    public virtual ICollection<UserRole> UserRoles { get; set; } = new List<UserRole>();
}
