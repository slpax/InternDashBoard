using System;
using System.Collections.Generic;
using InternDashBoard.Api.Models;
using Microsoft.EntityFrameworkCore;
using TaskModel = InternDashBoard.Api.Models.Task;

namespace InternDashBoard.Api.Data;

public partial class InternDashBoardContext : DbContext
{
    public InternDashBoardContext()
    {
    }

    public InternDashBoardContext(
        DbContextOptions<InternDashBoardContext> options)
        : base(options)
    {
    }

    public virtual DbSet<AccessRequest> AccessRequests { get; set; }

    public virtual DbSet<Announcement> Announcements { get; set; }

    public virtual DbSet<AuditLog> AuditLogs { get; set; }

    public virtual DbSet<CodeReview> CodeReviews { get; set; }

    public virtual DbSet<DailyStandup> DailyStandups { get; set; }

    public virtual DbSet<Department> Departments { get; set; }

    public virtual DbSet<EligibleIntern> EligibleInterns { get; set; }

    public virtual DbSet<FileAttachment> FileAttachments { get; set; }

    public virtual DbSet<InternProfile> InternProfiles { get; set; }

    public virtual DbSet<Notification> Notifications { get; set; }

    public virtual DbSet<NotificationDelivery> NotificationDeliveries { get; set; }

    public virtual DbSet<NotificationRecipient> NotificationRecipients { get; set; }

    public virtual DbSet<OnlineAttendance> OnlineAttendances { get; set; }

    public virtual DbSet<OnsiteAttendance> OnsiteAttendances { get; set; }

    public virtual DbSet<Permission> Permissions { get; set; }

    public virtual DbSet<Project> Projects { get; set; }

    public virtual DbSet<ProjectArtifact> ProjectArtifacts { get; set; }

    public virtual DbSet<ProjectMember> ProjectMembers { get; set; }

    public virtual DbSet<Role> Roles { get; set; }

    public virtual DbSet<TaskModel> Tasks { get; set; }

    public virtual DbSet<TaskComment> TaskComments { get; set; }

    public virtual DbSet<TaskStatusHistory> TaskStatusHistories { get; set; }

    public virtual DbSet<TelegramGroup> TelegramGroups { get; set; }

    public virtual DbSet<Ticket> Tickets { get; set; }

    public virtual DbSet<TicketAttachment> TicketAttachments { get; set; }

    public virtual DbSet<TicketCategory> TicketCategories { get; set; }

    public virtual DbSet<TicketComment> TicketComments { get; set; }

    public virtual DbSet<TicketStatusHistory> TicketStatusHistories { get; set; }

    public virtual DbSet<User> Users { get; set; }

    public virtual DbSet<UserRole> UserRoles { get; set; }

    /// <summary>True when the context runs on SQLite (set by Program.cs before model creation).</summary>
    public static bool UseSqliteDefaults { get; set; } = true;

    private static string NowSql() =>
        UseSqliteDefaults ? "CURRENT_TIMESTAMP" : "(getdate())";

    private static string UtcNowSql() =>
        UseSqliteDefaults ? "CURRENT_TIMESTAMP" : "(sysutcdatetime())";

    protected override void OnConfiguring(
        DbContextOptionsBuilder optionsBuilder)
    {
        if (!optionsBuilder.IsConfigured)
        {
            optionsBuilder.UseSqlServer(
                "Name=ConnectionStrings:DefaultConnection");
        }
    }

    protected override void OnModelCreating(
        ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AccessRequest>(entity =>
        {
            entity.HasKey(e => e.RequestId);

            entity.ToTable(
                "AccessRequests",
                "system");

            entity.Property(e => e.AccessLevel)
                .HasMaxLength(100);

            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql(NowSql());

            entity.Property(e => e.RequestedAt)
                .HasDefaultValueSql(NowSql());

            entity.Property(e => e.Status)
                .HasMaxLength(50)
                .HasDefaultValue("Pending");

            entity.Property(e => e.SystemName)
                .HasMaxLength(200);

            entity.Property(e => e.UpdatedAt)
                .HasDefaultValueSql(NowSql());

            entity.HasOne(d => d.ReviewedByUser)
                .WithMany(p =>
                    p.AccessRequestReviewedByUsers)
                .HasForeignKey(d =>
                    d.ReviewedByUserId)
                .HasConstraintName(
                    "FK_AccessRequests_Reviewer");

            entity.HasOne(d => d.User)
                .WithMany(p =>
                    p.AccessRequestUsers)
                .HasForeignKey(d =>
                    d.UserId)
                .OnDelete(
                    DeleteBehavior.ClientSetNull)
                .HasConstraintName(
                    "FK_AccessRequests_User");
        });

        modelBuilder.Entity<Announcement>(entity =>
        {
            entity.ToTable(
                "Announcements",
                "communication");

            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql(NowSql());

            entity.Property(e => e.Title)
                .HasMaxLength(255);

            entity.Property(e => e.UpdatedAt)
                .HasDefaultValueSql(NowSql());

            entity.HasOne(d => d.CreatedByUser)
                .WithMany(p => p.Announcements)
                .HasForeignKey(d =>
                    d.CreatedByUserId)
                .OnDelete(
                    DeleteBehavior.ClientSetNull)
                .HasConstraintName(
                    "FK_Announcements_User");

            entity.HasOne(d => d.Department)
                .WithMany(p => p.Announcements)
                .HasForeignKey(d =>
                    d.DepartmentId)
                .HasConstraintName(
                    "FK_Announcements_Department");
        });

        modelBuilder.Entity<AuditLog>(entity =>
        {
            entity.HasKey(e => e.AuditId);

            entity.ToTable(
                "AuditLogs",
                "system");

            entity.HasIndex(
                e => e.CreatedAt,
                "IX_AuditLogs_CreatedAt");

            entity.HasIndex(
                e => e.UserId,
                "IX_AuditLogs_UserId");

            entity.Property(e => e.Action)
                .HasMaxLength(100);

            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql(NowSql());

            entity.Property(e => e.EntityType)
                .HasMaxLength(100);

            entity.Property(e => e.IpAddress)
                .HasMaxLength(45);

            entity.HasOne(d => d.User)
                .WithMany(p => p.AuditLogs)
                .HasForeignKey(d =>
                    d.UserId)
                .HasConstraintName(
                    "FK_AuditLogs_User");
        });

        modelBuilder.Entity<CodeReview>(entity =>
        {
            entity.HasKey(e => e.ReviewId);

            entity.ToTable(
                "CodeReviews",
                "reviews");

            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql(NowSql());

            entity.Property(e => e.FeatureName)
                .HasMaxLength(255);

            entity.Property(e => e.Rating)
                .HasColumnType("decimal(3, 2)");

            entity.Property(e => e.Status)
                .HasMaxLength(50)
                .HasDefaultValue("Pending");

            entity.Property(e => e.UpdatedAt)
                .HasDefaultValueSql(NowSql());

            entity.HasOne(d => d.Artifact)
                .WithMany(p => p.CodeReviews)
                .HasForeignKey(d =>
                    d.ArtifactId)
                .HasConstraintName(
                    "FK_CodeReviews_Artifact");

            entity.HasOne(d => d.InternUser)
                .WithMany(p =>
                    p.CodeReviewInternUsers)
                .HasForeignKey(d =>
                    d.InternUserId)
                .OnDelete(
                    DeleteBehavior.ClientSetNull)
                .HasConstraintName(
                    "FK_CodeReviews_Intern");

            entity.HasOne(d => d.ReviewerUser)
                .WithMany(p =>
                    p.CodeReviewReviewerUsers)
                .HasForeignKey(d =>
                    d.ReviewerUserId)
                .OnDelete(
                    DeleteBehavior.ClientSetNull)
                .HasConstraintName(
                    "FK_CodeReviews_Reviewer");
        });

        modelBuilder.Entity<DailyStandup>(entity =>
        {
            entity.HasKey(e => e.StandupId);

            entity.ToTable(
                "DailyStandups",
                "tasks");

            entity.HasIndex(
                    e => new
                    {
                        e.UserId,
                        e.StandupDate
                    },
                    "UQ_DailyStandups_UserDate")
                .IsUnique();

            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql(NowSql());

            entity.Property(e => e.UpdatedAt)
                .HasDefaultValueSql(NowSql());

            entity.HasOne(d => d.User)
                .WithMany(p => p.DailyStandups)
                .HasForeignKey(d =>
                    d.UserId)
                .OnDelete(
                    DeleteBehavior.ClientSetNull)
                .HasConstraintName(
                    "FK_DailyStandups_User");
        });

        modelBuilder.Entity<Department>(entity =>
        {
            entity.HasKey(e => e.DepartmentId)
                .HasName("PK_Departments");

            entity.ToTable(
                "departments",
                "core");

            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql(NowSql());

            entity.Property(e => e.DepartmentName)
                .HasMaxLength(150);

            entity.Property(e => e.IsActive)
                .HasDefaultValue(true);
        });

        modelBuilder.Entity<EligibleIntern>(entity =>
        {
            entity.HasKey(e =>
                e.EligibleInternId);

            entity.ToTable(
                "EligibleInterns",
                "attendance");

            entity.HasIndex(e => e.FileNo)
                .IsUnique();

            entity.Property(e => e.FileNo)
                .HasMaxLength(50);

            entity.Property(e => e.LastSeenAt)
                .HasColumnType("datetime2");

            entity.Property(e => e.CreatedAt)
                .HasColumnType("datetime2");
        });

        modelBuilder.Entity<FileAttachment>(entity =>
        {
            entity.HasKey(e => e.AttachmentId);

            entity.ToTable(
                "FileAttachments",
                "system");

            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql(NowSql());

            entity.Property(e => e.FileName)
                .HasMaxLength(255);

            entity.Property(e => e.MimeType)
                .HasMaxLength(150);

            entity.HasOne(d => d.UploadedByUser)
                .WithMany(p =>
                    p.FileAttachments)
                .HasForeignKey(d =>
                    d.UploadedByUserId)
                .OnDelete(
                    DeleteBehavior.ClientSetNull)
                .HasConstraintName(
                    "FK_FileAttachments_User");
        });

        modelBuilder.Entity<InternProfile>(entity =>
        {
            entity.HasKey(e => e.UserId);

            entity.ToTable(
                "InternProfiles",
                "core");

            entity.Property(e => e.UserId)
                .ValueGeneratedNever();

            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql(NowSql());

            entity.Property(
                    e => e.InternshipStatus)
                .HasMaxLength(50)
                .HasDefaultValue("Active");

            entity.Property(e => e.Major)
                .HasMaxLength(200);

            entity.Property(e => e.University)
                .HasMaxLength(200);

            entity.Property(e => e.UpdatedAt)
                .HasDefaultValueSql(NowSql());

            entity.HasOne(d => d.MentorUser)
                .WithMany(p =>
                    p.InternProfileMentorUsers)
                .HasForeignKey(d =>
                    d.MentorUserId)
                .HasConstraintName(
                    "FK_InternProfiles_Mentor");

            entity.HasOne(d => d.SupervisorUser)
                .WithMany(p =>
                    p.InternProfileSupervisorUsers)
                .HasForeignKey(d =>
                    d.SupervisorUserId)
                .HasConstraintName(
                    "FK_InternProfiles_Supervisor");

            entity.HasOne(d => d.User)
                .WithOne(p =>
                    p.InternProfileUser)
                .HasForeignKey<InternProfile>(
                    d => d.UserId)
                .OnDelete(
                    DeleteBehavior.ClientSetNull)
                .HasConstraintName(
                    "FK_InternProfiles_User");
        });

        modelBuilder.Entity<Notification>(entity =>
        {
            entity.ToTable(
                "Notifications",
                "communication");

            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql(NowSql());

            entity.Property(
                    e => e.NotificationType)
                .HasMaxLength(100);

            entity.Property(
                    e => e.RelatedEntityType)
                .HasMaxLength(100);

            entity.Property(e => e.Title)
                .HasMaxLength(255);

            entity.HasOne(d => d.CreatedByUser)
                .WithMany(p => p.Notifications)
                .HasForeignKey(d =>
                    d.CreatedByUserId)
                .HasConstraintName(
                    "FK_Notifications_User");
        });

        modelBuilder.Entity<NotificationDelivery>(
            entity =>
            {
                entity.HasKey(e =>
                    e.DeliveryId);

                entity.ToTable(
                    "NotificationDeliveries",
                    "communication");

                entity.Property(e => e.Channel)
                    .HasMaxLength(50);

                entity.Property(e => e.CreatedAt)
                    .HasDefaultValueSql(NowSql());

                entity.Property(
                        e => e.DeliveryStatus)
                    .HasMaxLength(50)
                    .HasDefaultValue("Pending");

                entity.HasOne(d =>
                        d.Notification)
                    .WithMany(p =>
                        p.NotificationDeliveries)
                    .HasForeignKey(d =>
                        d.NotificationId)
                    .OnDelete(
                        DeleteBehavior.ClientSetNull)
                    .HasConstraintName(
                        "FK_NotificationDeliveries_Notification");
            });

        modelBuilder.Entity<NotificationRecipient>(
            entity =>
            {
                entity.HasKey(e => new
                {
                    e.NotificationId,
                    e.UserId
                });

                entity.ToTable(
                    "NotificationRecipients",
                    "communication");

                entity.HasOne(d =>
                        d.Notification)
                    .WithMany(p =>
                        p.NotificationRecipients)
                    .HasForeignKey(d =>
                        d.NotificationId)
                    .OnDelete(
                        DeleteBehavior.ClientSetNull)
                    .HasConstraintName(
                        "FK_NotificationRecipients_Notification");

                entity.HasOne(d => d.User)
                    .WithMany(p =>
                        p.NotificationRecipients)
                    .HasForeignKey(d =>
                        d.UserId)
                    .OnDelete(
                        DeleteBehavior.ClientSetNull)
                    .HasConstraintName(
                        "FK_NotificationRecipients_User");
            });

        modelBuilder.Entity<OnlineAttendance>(entity =>
        {
            entity.ToTable(
                "OnlineAttendance",
                "attendance");

            entity.HasIndex(
                e => new
                {
                    e.UserId,
                    e.AttendanceDate
                },
                "IX_OnlineAttendance_User_Date");

            entity.HasIndex(
                    e => e.ExternalRecordId,
                    "UQ_OnlineAttendance_External")
                .IsUnique();

            entity.Property(e =>
                    e.AttendanceStatus)
                .HasMaxLength(50);

            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql(NowSql());

            entity.Property(e =>
                    e.ExternalRecordId)
                .HasMaxLength(200);

            entity.Property(e => e.SourceSystem)
                .HasMaxLength(150)
                .HasDefaultValue(
                    "External Attendance System");

            entity.Property(e => e.SyncedAt)
                .HasDefaultValueSql(NowSql());

            entity.HasOne(d => d.User)
                .WithMany(p =>
                    p.OnlineAttendances)
                .HasForeignKey(d =>
                    d.UserId)
                .OnDelete(
                    DeleteBehavior.ClientSetNull)
                .HasConstraintName(
                    "FK_OnlineAttendance_User");
        });

        modelBuilder.Entity<OnsiteAttendance>(entity =>
        {
            entity.ToTable(
                "OnsiteAttendance",
                "attendance");

            entity.HasIndex(
                e => new
                {
                    e.UserId,
                    e.AttendanceDate
                },
                "IX_OnsiteAttendance_User_Date");

            entity.HasIndex(
                    e => e.ExternalRecordId,
                    "UQ_OnsiteAttendance_External")
                .IsUnique();

            entity.Property(e =>
                    e.AttendanceStatus)
                .HasMaxLength(50);

            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql(NowSql());

            entity.Property(e =>
                    e.ExternalRecordId)
                .HasMaxLength(200);

            entity.Property(e => e.SourceSystem)
                .HasMaxLength(150)
                .HasDefaultValue(
                    "External Attendance System");

            entity.Property(e => e.SyncedAt)
                .HasDefaultValueSql(NowSql());

            entity.HasOne(d => d.User)
                .WithMany(p =>
                    p.OnsiteAttendances)
                .HasForeignKey(d =>
                    d.UserId)
                .OnDelete(
                    DeleteBehavior.ClientSetNull)
                .HasConstraintName(
                    "FK_OnsiteAttendance_User");
        });

        modelBuilder.Entity<Permission>(entity =>
        {
            entity.ToTable(
                "Permissions",
                "security");

            entity.HasIndex(
                    e => e.PermissionKey,
                    "UQ_Permissions_Key")
                .IsUnique();

            entity.Property(e =>
                    e.PermissionKey)
                .HasMaxLength(150);
        });

        modelBuilder.Entity<Project>(entity =>
        {
            entity.ToTable(
                "Projects",
                "projects");

            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql(NowSql());

            entity.Property(e => e.ProjectName)
                .HasMaxLength(200);

            entity.Property(e => e.Status)
                .HasMaxLength(50)
                .HasDefaultValue("Active");

            entity.Property(e => e.UpdatedAt)
                .HasDefaultValueSql(NowSql());

            entity.HasOne(d => d.Department)
                .WithMany(p => p.Projects)
                .HasForeignKey(d =>
                    d.DepartmentId)
                .HasConstraintName(
                    "FK_Projects_Department");

            entity.HasOne(d => d.ManagerUser)
                .WithMany(p => p.Projects)
                .HasForeignKey(d =>
                    d.ManagerUserId)
                .HasConstraintName(
                    "FK_Projects_Manager");
        });

        modelBuilder.Entity<ProjectArtifact>(entity =>
        {
            entity.HasKey(e => e.ArtifactId);

            entity.ToTable(
                "ProjectArtifacts",
                "projects");

            entity.Property(e => e.ArtifactName)
                .HasMaxLength(255);

            entity.Property(e => e.ArtifactType)
                .HasMaxLength(100);

            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql(NowSql());

            entity.Property(e => e.UpdatedAt)
                .HasDefaultValueSql(NowSql());

            entity.HasOne(d => d.Project)
                .WithMany(p =>
                    p.ProjectArtifacts)
                .HasForeignKey(d =>
                    d.ProjectId)
                .OnDelete(
                    DeleteBehavior.ClientSetNull)
                .HasConstraintName(
                    "FK_ProjectArtifacts_Project");

            entity.HasOne(d => d.UploadedByUser)
                .WithMany(p =>
                    p.ProjectArtifacts)
                .HasForeignKey(d =>
                    d.UploadedByUserId)
                .OnDelete(
                    DeleteBehavior.ClientSetNull)
                .HasConstraintName(
                    "FK_ProjectArtifacts_User");
        });

        modelBuilder.Entity<ProjectMember>(entity =>
        {
            entity.HasKey(e => new
            {
                e.ProjectId,
                e.UserId
            });

            entity.ToTable(
                "ProjectMembers",
                "projects");

            entity.Property(e => e.JoinedAt)
                .HasDefaultValueSql(NowSql());

            entity.Property(e => e.ProjectRole)
                .HasMaxLength(100);

            entity.HasOne(d => d.Project)
                .WithMany(p =>
                    p.ProjectMembers)
                .HasForeignKey(d =>
                    d.ProjectId)
                .OnDelete(
                    DeleteBehavior.ClientSetNull)
                .HasConstraintName(
                    "FK_ProjectMembers_Project");

            entity.HasOne(d => d.User)
                .WithMany(p =>
                    p.ProjectMembers)
                .HasForeignKey(d =>
                    d.UserId)
                .OnDelete(
                    DeleteBehavior.ClientSetNull)
                .HasConstraintName(
                    "FK_ProjectMembers_User");
        });

        modelBuilder.Entity<Role>(entity =>
        {
            entity.ToTable(
                "Roles",
                "security");

            entity.HasIndex(
                    e => e.RoleName,
                    "UQ_Roles_RoleName")
                .IsUnique();

            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql(NowSql());

            entity.Property(e => e.IsActive)
                .HasDefaultValue(true);

            entity.Property(e => e.RoleName)
                .HasMaxLength(100);

            entity.HasMany(d => d.Permissions)
                .WithMany(p => p.Roles)
                .UsingEntity<Dictionary<string, object>>(
                    "RolePermission",

                    r => r.HasOne<Permission>()
                        .WithMany()
                        .HasForeignKey("PermissionId")
                        .OnDelete(
                            DeleteBehavior.ClientSetNull)
                        .HasConstraintName(
                            "FK_RolePermissions_Permissions"),

                    l => l.HasOne<Role>()
                        .WithMany()
                        .HasForeignKey("RoleId")
                        .OnDelete(
                            DeleteBehavior.ClientSetNull)
                        .HasConstraintName(
                            "FK_RolePermissions_Roles"),

                    j =>
                    {
                        j.HasKey(
                            "RoleId",
                            "PermissionId");

                        j.ToTable(
                            "RolePermissions",
                            "security");
                    });
        });

        modelBuilder.Entity<TaskModel>(entity =>
        {
            entity.ToTable(
                "Tasks",
                "tasks");

            entity.HasIndex(
                e => e.AssignedToUserId,
                "IX_Tasks_AssignedTo");

            entity.HasIndex(
                e => e.Status,
                "IX_Tasks_Status");

            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql(NowSql());

            entity.Property(e => e.Priority)
                .HasMaxLength(50)
                .HasDefaultValue("Medium");

            entity.Property(e => e.Status)
                .HasMaxLength(50)
                .HasDefaultValue("Not Started");

            entity.Property(e => e.TechStack)
                .HasMaxLength(255);

            entity.Property(e => e.Title)
                .HasMaxLength(255);

            entity.Property(e => e.UpdatedAt)
                .HasDefaultValueSql(NowSql());

            entity.HasOne(d => d.AssignedToUser)
                .WithMany(p =>
                    p.TaskAssignedToUsers)
                .HasForeignKey(d =>
                    d.AssignedToUserId)
                .OnDelete(
                    DeleteBehavior.ClientSetNull)
                .HasConstraintName(
                    "FK_Tasks_AssignedTo");

            entity.HasOne(d => d.CreatedByUser)
                .WithMany(p =>
                    p.TaskCreatedByUsers)
                .HasForeignKey(d =>
                    d.CreatedByUserId)
                .OnDelete(
                    DeleteBehavior.ClientSetNull)
                .HasConstraintName(
                    "FK_Tasks_CreatedBy");

            entity.HasOne(d => d.Project)
                .WithMany(p => p.Tasks)
                .HasForeignKey(d =>
                    d.ProjectId)
                .HasConstraintName(
                    "FK_Tasks_Project");
        });

        modelBuilder.Entity<TaskComment>(entity =>
        {
            entity.HasKey(e => e.CommentId);

            entity.ToTable(
                "TaskComments",
                "tasks");

            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql(NowSql());

            entity.Property(e => e.UpdatedAt)
                .HasDefaultValueSql(NowSql());

            entity.HasOne(d => d.Task)
                .WithMany(p =>
                    p.TaskComments)
                .HasForeignKey(d =>
                    d.TaskId)
                .OnDelete(
                    DeleteBehavior.ClientSetNull)
                .HasConstraintName(
                    "FK_TaskComments_Task");

            entity.HasOne(d => d.User)
                .WithMany(p =>
                    p.TaskComments)
                .HasForeignKey(d =>
                    d.UserId)
                .OnDelete(
                    DeleteBehavior.ClientSetNull)
                .HasConstraintName(
                    "FK_TaskComments_User");
        });

        modelBuilder.Entity<TaskStatusHistory>(entity =>
        {
            entity.HasKey(e => e.HistoryId);

            entity.ToTable(
                "TaskStatusHistory",
                "tasks");

            entity.Property(e => e.ChangedAt)
                .HasDefaultValueSql(NowSql());

            entity.Property(e => e.NewStatus)
                .HasMaxLength(50);

            entity.Property(e => e.OldStatus)
                .HasMaxLength(50);

            entity.HasOne(d => d.ChangedByUser)
                .WithMany(p =>
                    p.TaskStatusHistories)
                .HasForeignKey(d =>
                    d.ChangedByUserId)
                .OnDelete(
                    DeleteBehavior.ClientSetNull)
                .HasConstraintName(
                    "FK_TaskStatusHistory_User");

            entity.HasOne(d => d.Task)
                .WithMany(p =>
                    p.TaskStatusHistories)
                .HasForeignKey(d =>
                    d.TaskId)
                .OnDelete(
                    DeleteBehavior.ClientSetNull)
                .HasConstraintName(
                    "FK_TaskStatusHistory_Task");
        });

        modelBuilder.Entity<TelegramGroup>(entity =>
        {
            entity.ToTable(
                "TelegramGroups",
                "communication");

            entity.HasIndex(
                    e => e.ChatId,
                    "UQ_TelegramGroups_ChatId")
                .IsUnique();

            entity.Property(e => e.ChatId)
                .HasMaxLength(200);

            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql(NowSql());

            entity.Property(e => e.GroupName)
                .HasMaxLength(200);

            entity.Property(e => e.IsActive)
                .HasDefaultValue(true);

            entity.HasOne(d => d.Department)
                .WithMany(p =>
                    p.TelegramGroups)
                .HasForeignKey(d =>
                    d.DepartmentId)
                .HasConstraintName(
                    "FK_TelegramGroups_Department");
        });

        modelBuilder.Entity<Ticket>(entity =>
        {
            entity.ToTable(
                "Tickets",
                "tickets");

            entity.HasIndex(
                e => e.AssignedToUserId,
                "IX_Tickets_AssignedTo");

            entity.HasIndex(
                e => e.Status,
                "IX_Tickets_Status");

            entity.HasIndex(
                    e => e.TicketNumber,
                    "UQ_Tickets_Number")
                .IsUnique();

            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql(NowSql());

            entity.Property(e => e.Priority)
                .HasMaxLength(50)
                .HasDefaultValue("Medium");

            entity.Property(e => e.Status)
                .HasMaxLength(50)
                .HasDefaultValue("Open");

            entity.Property(e => e.TicketNumber)
                .HasMaxLength(50);

            entity.Property(e => e.Title)
                .HasMaxLength(255);

            entity.Property(e => e.UpdatedAt)
                .HasDefaultValueSql(NowSql());

            entity.HasOne(d =>
                    d.AssignedToUser)
                .WithMany(p =>
                    p.TicketAssignedToUsers)
                .HasForeignKey(d =>
                    d.AssignedToUserId)
                .HasConstraintName(
                    "FK_Tickets_AssignedTo");

            entity.HasOne(d => d.Category)
                .WithMany(p => p.Tickets)
                .HasForeignKey(d =>
                    d.CategoryId)
                .HasConstraintName(
                    "FK_Tickets_Category");

            entity.HasOne(d =>
                    d.CreatedByUser)
                .WithMany(p =>
                    p.TicketCreatedByUsers)
                .HasForeignKey(d =>
                    d.CreatedByUserId)
                .OnDelete(
                    DeleteBehavior.ClientSetNull)
                .HasConstraintName(
                    "FK_Tickets_CreatedBy");
        });

        modelBuilder.Entity<TicketAttachment>(entity =>
        {
            entity.HasKey(e => e.AttachmentId);

            entity.ToTable(
                "TicketAttachments",
                "tickets");

            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql(NowSql());

            entity.Property(e => e.FileName)
                .HasMaxLength(255);

            entity.Property(e => e.MimeType)
                .HasMaxLength(150);

            entity.HasOne(d => d.Ticket)
                .WithMany(p =>
                    p.TicketAttachments)
                .HasForeignKey(d =>
                    d.TicketId)
                .OnDelete(
                    DeleteBehavior.ClientSetNull)
                .HasConstraintName(
                    "FK_TicketAttachments_Ticket");

            entity.HasOne(d =>
                    d.UploadedByUser)
                .WithMany(p =>
                    p.TicketAttachments)
                .HasForeignKey(d =>
                    d.UploadedByUserId)
                .OnDelete(
                    DeleteBehavior.ClientSetNull)
                .HasConstraintName(
                    "FK_TicketAttachments_User");
        });

        modelBuilder.Entity<TicketCategory>(entity =>
        {
            entity.HasKey(e => e.CategoryId);

            entity.ToTable(
                "TicketCategories",
                "tickets");

            entity.HasIndex(
                    e => e.CategoryName,
                    "UQ_TicketCategories_Name")
                .IsUnique();

            entity.Property(e => e.CategoryName)
                .HasMaxLength(100);

            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql(NowSql());

            entity.Property(e => e.IsActive)
                .HasDefaultValue(true);
        });

        modelBuilder.Entity<TicketComment>(entity =>
        {
            entity.HasKey(e => e.CommentId);

            entity.ToTable(
                "TicketComments",
                "tickets");

            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql(NowSql());

            entity.Property(e => e.UpdatedAt)
                .HasDefaultValueSql(NowSql());

            entity.HasOne(d => d.Ticket)
                .WithMany(p =>
                    p.TicketComments)
                .HasForeignKey(d =>
                    d.TicketId)
                .OnDelete(
                    DeleteBehavior.ClientSetNull)
                .HasConstraintName(
                    "FK_TicketComments_Ticket");

            entity.HasOne(d => d.User)
                .WithMany(p =>
                    p.TicketComments)
                .HasForeignKey(d =>
                    d.UserId)
                .OnDelete(
                    DeleteBehavior.ClientSetNull)
                .HasConstraintName(
                    "FK_TicketComments_User");
        });

        modelBuilder.Entity<TicketStatusHistory>(entity =>
        {
            entity.HasKey(e => e.HistoryId);

            entity.ToTable(
                "TicketStatusHistory",
                "tickets");

            entity.Property(e => e.ChangedAt)
                .HasDefaultValueSql(NowSql());

            entity.Property(e => e.NewStatus)
                .HasMaxLength(50);

            entity.Property(e => e.OldStatus)
                .HasMaxLength(50);

            entity.HasOne(d =>
                    d.ChangedByUser)
                .WithMany(p =>
                    p.TicketStatusHistories)
                .HasForeignKey(d =>
                    d.ChangedByUserId)
                .OnDelete(
                    DeleteBehavior.ClientSetNull)
                .HasConstraintName(
                    "FK_TicketStatusHistory_User");

            entity.HasOne(d => d.Ticket)
                .WithMany(p =>
                    p.TicketStatusHistories)
                .HasForeignKey(d =>
                    d.TicketId)
                .OnDelete(
                    DeleteBehavior.ClientSetNull)
                .HasConstraintName(
                    "FK_TicketStatusHistory_Ticket");
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable(
                "Users",
                "core");

            entity.HasIndex(
                e => e.DepartmentId,
                "IX_Users_DepartmentId");

            entity.HasIndex(
                e => e.FileNo,
                "IX_Users_FileNo");

            entity.HasIndex(
                    e => e.BadgeId,
                    "UQ_Users_BadgeId")
                .IsUnique();

            entity.HasIndex(
                    e => e.Email,
                    "UQ_Users_Email")
                .IsUnique();

            entity.HasIndex(
                    e => e.FileNo,
                    "UQ_Users_FileNo")
                .IsUnique();

            entity.Property(e => e.BadgeId)
                .HasMaxLength(100);

            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql(NowSql());

            entity.Property(e => e.Email)
                .HasMaxLength(320);

            entity.Property(e => e.FileNo)
                .HasMaxLength(100);

            entity.Property(e => e.FullName)
                .HasMaxLength(200);

            entity.Property(e => e.Phone)
                .HasMaxLength(30);

            entity.Property(e => e.IsActive)
                .HasDefaultValue(true);

            entity.Property(e => e.UpdatedAt)
                .HasDefaultValueSql(NowSql());

            entity.HasOne(d => d.Department)
                .WithMany(p => p.Users)
                .HasForeignKey(d =>
                    d.DepartmentId)
                .HasConstraintName(
                    "FK_Users_Departments");
        });

        modelBuilder.Entity<UserRole>(entity =>
        {
            entity.HasKey(e => new
            {
                e.UserId,
                e.RoleId
            });

            entity.ToTable(
                "UserRoles",
                "security");

            entity.Property(e => e.AssignedAt)
                .HasDefaultValueSql(NowSql());

            entity.HasOne(d => d.Role)
                .WithMany(p => p.UserRoles)
                .HasForeignKey(d =>
                    d.RoleId)
                .OnDelete(
                    DeleteBehavior.ClientSetNull)
                .HasConstraintName(
                    "FK_UserRoles_Roles");

            entity.HasOne(d => d.User)
                .WithMany(p => p.UserRoles)
                .HasForeignKey(d =>
                    d.UserId)
                .OnDelete(
                    DeleteBehavior.ClientSetNull)
                .HasConstraintName(
                    "FK_UserRoles_Users");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(
        ModelBuilder modelBuilder);
}