using InternDashBoard.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TaskModel = InternDashBoard.Api.Models.Task;

namespace InternDashBoard.Api.Data;

/// <summary>
/// Creates the initial roles, permissions and demo data (KFMC training portal)
/// the first time the database is empty.
/// Demo accounts: FileNo 13466 (intern) / 90001 (admin), password 12345678.
/// </summary>
public static class DbSeeder
{
    public const string DemoPassword = "12345678";

    public static async System.Threading.Tasks.Task SeedAsync(
        InternDashBoardContext db,
        IPasswordHasher<User> hasher)
    {
        if (await db.Users.AnyAsync())
        {
            return;
        }

        var now = DateTime.Now;

        // ---------------- Departments ----------------
        var department = new Department
        {
            DepartmentName = "إدارة التدريب",
            Description = "إدارة التدريب والتطوير - مدينة الملك فهد الطبية",
            IsActive = true,
            CreatedAt = now
        };
        db.Departments.Add(department);

        // ---------------- Roles & permissions ----------------
        var roleAdmin = new Role { RoleName = "Admin", Description = "مشرف النظام", IsActive = true, CreatedAt = now };
        var roleManager = new Role { RoleName = "Manager", Description = "مدير التدريب", IsActive = true, CreatedAt = now };
        var roleIntern = new Role { RoleName = "Intern", Description = "متدرب", IsActive = true, CreatedAt = now };
        db.Roles.AddRange(roleAdmin, roleManager, roleIntern);

        var permissionKeys = new[]
        {
            "interns.view", "attendance.view", "attendance.view_all", "attendance.export",
            "tasks.manage", "projects.manage", "users.manage", "reviews.manage",
            "tickets.manage", "announcements.manage"
        };
        var permissions = permissionKeys.Select(k => new Permission
        {
            PermissionKey = k,
            Description = k
        }).ToList();
        db.Permissions.AddRange(permissions);

        await db.SaveChangesAsync();

        // Role -> permissions
        foreach (var p in permissions)
        {
            roleAdmin.Permissions.Add(p);
            if (p.PermissionKey != "users.manage") roleManager.Permissions.Add(p);
            if (p.PermissionKey == "attendance.view") roleIntern.Permissions.Add(p);
        }

        // ---------------- Users ----------------
        var admin = new User
        {
            FileNo = "90001",
            FullName = "مدير التدريب",
            Email = "admin@kfmc.local",
            Phone = "0500000001",
            DepartmentId = department.DepartmentId,
            IsActive = true,
            CreatedAt = now,
            UpdatedAt = now
        };
        admin.PasswordHash = hasher.HashPassword(admin, DemoPassword);

        var malik = new User
        {
            FileNo = "13466",
            FullName = "مالك",
            Email = "malik@kfmc.local",
            Phone = "0590851169",
            DepartmentId = department.DepartmentId,
            IsActive = true,
            CreatedAt = now,
            UpdatedAt = now
        };
        malik.PasswordHash = hasher.HashPassword(malik, DemoPassword);

        var sara = new User
        {
            FileNo = "13467",
            FullName = "سارة",
            Email = "sara@kfmc.local",
            Phone = "0500000002",
            DepartmentId = department.DepartmentId,
            IsActive = true,
            CreatedAt = now,
            UpdatedAt = now
        };
        sara.PasswordHash = hasher.HashPassword(sara, DemoPassword);

        var abdullah = new User
        {
            FileNo = "13468",
            FullName = "عبدالله",
            Email = "abdullah@kfmc.local",
            Phone = "0500000003",
            DepartmentId = department.DepartmentId,
            IsActive = true,
            CreatedAt = now,
            UpdatedAt = now
        };
        abdullah.PasswordHash = hasher.HashPassword(abdullah, DemoPassword);

        db.Users.AddRange(admin, malik, sara, abdullah);
        await db.SaveChangesAsync();

        db.UserRoles.AddRange(
            new UserRole { UserId = admin.UserId, RoleId = roleAdmin.RoleId, AssignedAt = now },
            new UserRole { UserId = admin.UserId, RoleId = roleManager.RoleId, AssignedAt = now },
            new UserRole { UserId = malik.UserId, RoleId = roleIntern.RoleId, AssignedAt = now },
            new UserRole { UserId = sara.UserId, RoleId = roleIntern.RoleId, AssignedAt = now },
            new UserRole { UserId = abdullah.UserId, RoleId = roleIntern.RoleId, AssignedAt = now });

        // Eligible file numbers (normally synced from the external attendance site)
        foreach (var u in new[] { malik, sara, abdullah })
        {
            db.EligibleInterns.Add(new EligibleIntern
            {
                FileNo = u.FileNo!,
                LastSeenAt = now,
                CreatedAt = now
            });
        }

        // Intern profile for Malik
        db.InternProfiles.Add(new InternProfile
        {
            UserId = malik.UserId,
            University = "جامعة الملك سعود",
            Major = "هندسة البرمجيات",
            GraduationYear = 2027,
            InternshipStartDate = new DateOnly(2026, 6, 28),
            InternshipEndDate = new DateOnly(2026, 8, 20),
            SupervisorUserId = admin.UserId,
            MentorUserId = admin.UserId,
            InternshipStatus = "Active",
            CreatedAt = now,
            UpdatedAt = now
        });

        await db.SaveChangesAsync();

        // ---------------- Projects ----------------
        var project1 = new Project
        {
            ProjectName = "بوابة التدريب",
            Description = "منصة موحدة لمتابعة حضور ومهام ومشاريع المتدربين.",
            DepartmentId = department.DepartmentId,
            ManagerUserId = admin.UserId,
            Status = "Active",
            StartDate = new DateOnly(2026, 6, 28),
            EndDate = new DateOnly(2026, 8, 20),
            CreatedAt = now,
            UpdatedAt = now
        };
        var project2 = new Project
        {
            ProjectName = "لوحة تقارير الحضور",
            Description = "تقارير أسبوعية ومؤشرات أداء لإدارة التدريب.",
            DepartmentId = department.DepartmentId,
            ManagerUserId = admin.UserId,
            Status = "Active",
            StartDate = new DateOnly(2026, 7, 12),
            EndDate = new DateOnly(2026, 8, 20),
            CreatedAt = now,
            UpdatedAt = now
        };
        db.Projects.AddRange(project1, project2);
        await db.SaveChangesAsync();

        db.ProjectMembers.AddRange(
            new ProjectMember { ProjectId = project1.ProjectId, UserId = admin.UserId, ProjectRole = "مدير المشروع", JoinedAt = now },
            new ProjectMember { ProjectId = project1.ProjectId, UserId = malik.UserId, ProjectRole = "مطور", JoinedAt = now },
            new ProjectMember { ProjectId = project1.ProjectId, UserId = sara.UserId, ProjectRole = "محللة نظم", JoinedAt = now },
            new ProjectMember { ProjectId = project2.ProjectId, UserId = admin.UserId, ProjectRole = "مدير المشروع", JoinedAt = now },
            new ProjectMember { ProjectId = project2.ProjectId, UserId = malik.UserId, ProjectRole = "مطور", JoinedAt = now });

        // ---------------- Tasks ----------------
        var task1 = new TaskModel
        {
            Title = "Build the training portal homepage",
            Description = "Include links to attendance, tasks and projects.",
            CreatedByUserId = admin.UserId,
            AssignedToUserId = malik.UserId,
            ProjectId = project1.ProjectId,
            TechStack = "React, ASP.NET Core",
            Status = "In Progress",
            Priority = "High",
            StartDate = new DateOnly(2026, 8, 17),
            DueDate = new DateOnly(2026, 8, 20),
            IsArchived = false,
            CreatedAt = now,
            UpdatedAt = now
        };
        var task2 = new TaskModel
        {
            Title = "Document the attendance export flow",
            Description = "Write a short guide for managers exporting the Excel report.",
            CreatedByUserId = admin.UserId,
            AssignedToUserId = malik.UserId,
            ProjectId = project1.ProjectId,
            TechStack = "Technical Writing",
            Status = "Completed",
            Priority = "Medium",
            StartDate = new DateOnly(2026, 8, 3),
            DueDate = new DateOnly(2026, 8, 12),
            CompletedAt = new DateTime(2026, 8, 11, 13, 20, 0),
            IsArchived = false,
            CreatedAt = now,
            UpdatedAt = now
        };
        db.Tasks.AddRange(task1, task2);
        await db.SaveChangesAsync();

        db.TaskStatusHistories.AddRange(
            new TaskStatusHistory { TaskId = task1.TaskId, ChangedByUserId = admin.UserId, OldStatus = null, NewStatus = "Not Started", ChangedAt = new DateTime(2026, 8, 17, 9, 0, 0) },
            new TaskStatusHistory { TaskId = task1.TaskId, ChangedByUserId = malik.UserId, OldStatus = "Not Started", NewStatus = "In Progress", ChangedAt = new DateTime(2026, 8, 18, 10, 0, 0) },
            new TaskStatusHistory { TaskId = task2.TaskId, ChangedByUserId = admin.UserId, OldStatus = null, NewStatus = "Not Started", ChangedAt = new DateTime(2026, 8, 3, 9, 0, 0) },
            new TaskStatusHistory { TaskId = task2.TaskId, ChangedByUserId = malik.UserId, OldStatus = "In Progress", NewStatus = "Completed", ChangedAt = new DateTime(2026, 8, 11, 13, 20, 0) });

        // ---------------- Reviews ----------------
        var reviewSeeds = new (string Name, string Feedback, decimal Rating, DateTime When)[]
        {
            ("تقييم الأسبوع الأول", "التزام ممتاز بمواعيد الحضور وسرعة في التعلم.", 4.5m, new DateTime(2026, 7, 9, 10, 0, 0)),
            ("تقييم الأسبوع الثاني", "تنفيذ جيد للمهام المطلوبة مع ملاحظات بسيطة على التوثيق.", 4.5m, new DateTime(2026, 7, 16, 10, 0, 0)),
            ("تقييم الأسبوع الثالث", "تحسن واضح في تنظيم الكود والتعامل مع المهام.", 5m, new DateTime(2026, 7, 23, 10, 0, 0)),
            ("تقييم الأسبوع الرابع", "أداء متوازن والتزام كامل بالمهام المسندة.", 5m, new DateTime(2026, 7, 30, 10, 0, 0)),
            ("تقييم الأسبوع الخامس", "انضباط عالٍ في الحضور والتسليم في الوقت المحدد.", 5m, new DateTime(2026, 8, 6, 10, 0, 0))
        };
        foreach (var r in reviewSeeds)
        {
            db.CodeReviews.Add(new CodeReview
            {
                InternUserId = malik.UserId,
                ReviewerUserId = admin.UserId,
                FeatureName = r.Name,
                Feedback = r.Feedback,
                Rating = r.Rating,
                Status = "Reviewed",
                CreatedAt = r.When,
                ReviewedAt = r.When,
                UpdatedAt = r.When
            });
        }

        // ---------------- Announcements & notifications ----------------
        var announcements = new (string Title, string Body, DateTime When)[]
        {
            ("Daily team meeting", "We'll meet at 9:00 AM in room 204.", now.AddMinutes(-10)),
            ("Project review", "Today's review has moved to 1:00 PM.", now.AddHours(-2)),
            ("Training log reminder", "Please upload your signed log by Thursday.", now.AddDays(-1)),
            ("Weekly reports", "Starting next week, reports are due on Tuesday.", now.AddDays(-3))
        };
        foreach (var a in announcements)
        {
            db.Announcements.Add(new Announcement
            {
                Title = a.Title,
                Body = a.Body,
                CreatedByUserId = admin.UserId,
                DepartmentId = null,
                IsPublished = true,
                PublishedAt = a.When,
                CreatedAt = a.When,
                UpdatedAt = a.When
            });
        }

        var notifications = new (string Type, string Title, string Body, DateTime When, string? EntityType, int? EntityId, bool Read)[]
        {
            ("Task", "مهمة جديدة", "أُسندت إليك مهمة تصميم الصفحة الرئيسية.", now.AddMinutes(-35), "Task", task1.TaskId, false),
            ("Ticket", "رد على تذكرتك", "أضاف فريق الدعم ردًا على التذكرة رقم 1041.", now.AddHours(-3), "Ticket", null, false),
            ("Review", "تقييم جديد", "أضاف مشرفك تقييم الأسبوع الماضي.", now.AddDays(-1), "Review", null, true),
            ("Attendance", "تحديث الحضور", "سجّل وقت انصرافك ليوم الأربعاء.", now.AddDays(-2), "Attendance", null, true)
        };
        foreach (var n in notifications)
        {
            var entity = new Notification
            {
                NotificationType = n.Type,
                Title = n.Title,
                Body = n.Body,
                CreatedByUserId = admin.UserId,
                RelatedEntityType = n.EntityType,
                RelatedEntityId = n.EntityId,
                CreatedAt = n.When
            };
            db.Notifications.Add(entity);
            await db.SaveChangesAsync();
            db.NotificationRecipients.Add(new NotificationRecipient
            {
                NotificationId = entity.NotificationId,
                UserId = malik.UserId,
                ReadAt = n.Read ? n.When.AddMinutes(5) : null
            });
        }

        // ---------------- Tickets ----------------
        var categories = new[]
        {
            new TicketCategory { CategoryName = "عام", Description = "استفسارات عامة", IsActive = true, CreatedAt = now },
            new TicketCategory { CategoryName = "الحضور", Description = "طلبات متعلقة بسجل الحضور", IsActive = true, CreatedAt = now },
            new TicketCategory { CategoryName = "المهام والمشاريع", Description = "طلبات متعلقة بالمهام والمشاريع", IsActive = true, CreatedAt = now },
            new TicketCategory { CategoryName = "الحساب", Description = "مشاكل تسجيل الدخول والحساب", IsActive = true, CreatedAt = now }
        };
        db.TicketCategories.AddRange(categories);
        await db.SaveChangesAsync();

        var generalCat = categories[0].CategoryId;
        var ticketSeeds = new (string Number, string Title, string Desc, string Priority, string Status, DateTime When, int Category)[]
        {
            ("1047", "Signature needed on my attendance sheet", "I need my attendance sheet signed by my supervisor for this week.", "High", "Open", new DateTime(2026, 8, 20, 10, 0, 0), 1),
            ("1046", "Approval for this week's training log", "Please review and approve the training log I uploaded for this week.", "High", "Open", new DateTime(2026, 8, 20, 9, 0, 0), 0),
            ("1045", "Missing attachment in my evaluation", "The evaluation attachment is missing from my account page.", "High", "Open", new DateTime(2026, 8, 19, 11, 0, 0), 2),
            ("1044", "Please sign my training completion form", "I need the training completion form signed before Thursday.", "High", "Open", new DateTime(2026, 8, 19, 9, 30, 0), 0),
            ("1043", "Unable to upload my report", "The upload button shows an error whenever I try to attach my weekly report.", "High", "Open", new DateTime(2026, 8, 18, 12, 0, 0), 0),
            ("1042", "Trouble signing in to the training portal", "I was signed out several times while working on my tasks.", "High", "Open", new DateTime(2026, 8, 18, 9, 0, 0), 3),
            ("1041", "Cannot access project files", "The project files page shows an empty list for my account.", "Medium", "In Progress", new DateTime(2026, 8, 17, 10, 0, 0), 2)
        };

        Ticket? ticket1041 = null;
        foreach (var t in ticketSeeds)
        {
            var catId = categories[t.Category].CategoryId;
            var ticket = new Ticket
            {
                TicketNumber = t.Number,
                CreatedByUserId = malik.UserId,
                AssignedToUserId = admin.UserId,
                CategoryId = catId,
                Title = t.Title,
                Description = t.Desc,
                Priority = t.Priority,
                Status = t.Status,
                CreatedAt = t.When,
                UpdatedAt = t.When
            };
            db.Tickets.Add(ticket);
            await db.SaveChangesAsync();
            db.TicketStatusHistories.Add(new TicketStatusHistory
            {
                TicketId = ticket.TicketId,
                ChangedByUserId = admin.UserId,
                OldStatus = null,
                NewStatus = t.Status,
                ChangedAt = t.When
            });
            if (t.Number == "1041") ticket1041 = ticket;
        }

        if (ticket1041 != null)
        {
            db.TicketComments.AddRange(
                new TicketComment { TicketId = ticket1041.TicketId, UserId = admin.UserId, Body = "تم استلام طلبك وجارٍ التحقق من صلاحيات الملفات.", CreatedAt = new DateTime(2026, 8, 17, 12, 30, 0), UpdatedAt = new DateTime(2026, 8, 17, 12, 30, 0) },
                new TicketComment { TicketId = ticket1041.TicketId, UserId = malik.UserId, Body = "شكرًا لكم، ما زلت لا أرى الملفات.", CreatedAt = new DateTime(2026, 8, 18, 9, 15, 0), UpdatedAt = new DateTime(2026, 8, 18, 9, 15, 0) });
        }

        // ---------------- Attendance (40 workdays: Jun 28 - Aug 20, 2026) ----------------
        // (date, OnSite/Online, checkIn, checkOut, status)
        var onlineDates = new HashSet<string> { "2026-08-19", "2026-08-13", "2026-08-11", "2026-08-05", "2026-08-02" };
        var recent = new (string Date, string In, string? Out, string Status)[]
        {
            ("2026-08-20", "08:24", "16:06", "Late"),
            ("2026-08-19", "07:55", "15:31", "Present"),
            ("2026-08-18", "08:00", "15:30", "Present"),
            ("2026-08-17", "07:57", "15:27", "Present"),
            ("2026-08-16", "08:00", "15:42", "Present"),
            ("2026-08-13", "08:18", "15:24", "Late"),
            ("2026-08-12", "08:00", "15:00", "Present"),
            ("2026-08-11", "07:53", null, "Present"),
            ("2026-08-10", "07:58", "14:52", "Present"),
            ("2026-08-09", "08:00", "15:00", "Present"),
            ("2026-08-06", "08:12", null, "Late"),
            ("2026-08-05", "07:56", null, "Present"),
            ("2026-08-04", "07:54", "13:54", "Present"),
            ("2026-08-03", "08:16", null, "Late"),
            ("2026-08-02", "08:00", null, "Present"),
            ("2026-07-30", "08:20", "16:20", "Late")
        };
        var recentSet = new HashSet<string>(recent.Select(r => r.Date));

        var zeroHourEarlier = new HashSet<string>
        {
            "2026-06-30", "2026-07-01", "2026-07-08", "2026-07-15", "2026-07-22", "2026-07-29"
        };
        var lateEarlier = new HashSet<string>
        {
            "2026-06-29", "2026-07-06", "2026-07-13", "2026-07-20", "2026-07-27"
        };

        var rows = new List<(string Date, string In, string? Out, string Status)>();
        // earlier 24 workdays: Sundays 2026-06-28 .. 2026-07-27
        for (var d = new DateOnly(2026, 6, 28); d <= new DateOnly(2026, 7, 29); d = d.AddDays(1))
        {
            if (d.DayOfWeek == DayOfWeek.Friday || d.DayOfWeek == DayOfWeek.Saturday) continue;
            var key = d.ToString("yyyy-MM-dd");
            if (recentSet.Contains(key)) continue;
            var isLate = lateEarlier.Contains(key);
            var status = isLate ? "Late" : "Present";
            if (zeroHourEarlier.Contains(key))
            {
                rows.Add((key, isLate ? "08:14" : "07:56", null, status));
            }
            else
            {
                rows.Add((key, isLate ? "08:12" : "08:00",
                    isLate ? "15:24" : "15:12", status));
            }
        }
        rows.AddRange(recent);

        // Adjust hours so totals match the KFMC report (209.53 h over 29 worked days).
        var workedEarlier = rows.Where(r => r.Date.CompareTo("2026-07-30") < 0 && r.Out != null).OrderBy(r => r.Date).ToList();
        var idx = 0;
        for (var i = 0; i < rows.Count; i++)
        {
            var r = rows[i];
            if (r.Date.CompareTo("2026-07-30") < 0 && r.Out != null)
            {
                var order = workedEarlier.FindIndex(x => x.Date == r.Date);
                var isLateDay = r.Status == "Late";
                if (order < 15)
                    r = (r.Date, isLateDay ? "08:12" : "08:00", isLateDay ? "15:24" : "15:12", r.Status); // 7.20 h
                else if (order < 17) r = (r.Date, "07:59", "15:10", r.Status);  // 7.18 h
                else r = (r.Date, "07:59", "15:09", r.Status);                   // 7.17 h
                rows[i] = r;
            }
        }

        foreach (var r in rows)
        {
            var date = DateOnly.Parse(r.Date);
            var checkIn = DateTime.Parse($"{r.Date}T{r.In}:00");
            DateTime? checkOut = r.Out == null ? null : DateTime.Parse($"{r.Date}T{r.Out}:00");
            var externalId = $"SEED:{malik.FileNo}:{r.Date.Replace("-", "")}:{(onlineDates.Contains(r.Date) ? "Online" : "OnSite")}";

            if (onlineDates.Contains(r.Date))
            {
                db.OnlineAttendances.Add(new OnlineAttendance
                {
                    UserId = malik.UserId,
                    ExternalRecordId = externalId,
                    AttendanceDate = date,
                    CheckInTime = checkIn,
                    CheckOutTime = checkOut,
                    AttendanceStatus = r.Status,
                    SourceSystem = "External Attendance System",
                    SyncedAt = now,
                    CreatedAt = now
                });
            }
            else
            {
                db.OnsiteAttendances.Add(new OnsiteAttendance
                {
                    UserId = malik.UserId,
                    ExternalRecordId = externalId,
                    AttendanceDate = date,
                    CheckInTime = checkIn,
                    CheckOutTime = checkOut,
                    AttendanceStatus = r.Status,
                    SourceSystem = "External Attendance System",
                    SyncedAt = now,
                    CreatedAt = now
                });
            }
        }

        await db.SaveChangesAsync();
    }
}
