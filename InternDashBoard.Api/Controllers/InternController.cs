using InternDashBoard.Api.Data;
using InternDashBoard.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InternDashBoard.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class InternController : ControllerBase
{
    private readonly InternDashBoardContext _context;

    public InternController(InternDashBoardContext context)
    {
        _context = context;
    }

    // Gets all intern profiles.
    [HttpGet]
    public async System.Threading.Tasks.Task<IActionResult> GetIntern()
    {
        var intern = await _context.InternProfiles
            .AsNoTracking()
            .ToListAsync();

        return Ok(intern);
    }

    // Creates a new intern profile.
    [HttpPost]
    public async System.Threading.Tasks.Task<IActionResult> CreateIntern(
        CreateInternRequest request)
    {
        // Checks if the UserId exists.
        var userExists = await _context.Users
            .AnyAsync(u => u.UserId == request.UserId);

        if (!userExists)
        {
            return BadRequest("The UserId does not exist.");
        }

        var intern = new InternProfile
        {
            UserId = request.UserId,
            University = request.University,
            Major = request.Major,
            GraduationYear = request.GraduationYear,
            InternshipStartDate = request.InternshipStartDate,
            InternshipEndDate = request.InternshipEndDate,
            SupervisorUserId = request.SupervisorUserId,
            MentorUserId = request.MentorUserId,
            InternshipStatus = request.InternshipStatus,
            Notes = request.Notes
        };

        _context.InternProfiles.Add(intern);

        await _context.SaveChangesAsync();

        return Ok(intern);
    }

    // Updates an intern profile.
    [HttpPut("{id}")]
    public async System.Threading.Tasks.Task<IActionResult> UpdateIntern(
        int id,
        CreateInternRequest request)
    {
        // Finds the intern.
        var intern = await _context.InternProfiles
            .FindAsync(id);

        if (intern == null)
        {
            return NotFound("Intern not found.");
        }

        // Updates the information.
        intern.University = request.University;
        intern.Major = request.Major;
        intern.GraduationYear = request.GraduationYear;
        intern.InternshipStartDate = request.InternshipStartDate;
        intern.InternshipEndDate = request.InternshipEndDate;
        intern.SupervisorUserId = request.SupervisorUserId;
        intern.MentorUserId = request.MentorUserId;
        intern.InternshipStatus = request.InternshipStatus;
        intern.Notes = request.Notes;

        await _context.SaveChangesAsync();

        return Ok(intern);
    }

    // Deletes an intern profile.
    [HttpDelete("{id}")]
    public async System.Threading.Tasks.Task<IActionResult> DeleteIntern(
        int id)
    {
        // Finds the intern.
        var intern = await _context.InternProfiles
            .FindAsync(id);

        if (intern == null)
        {
            return NotFound("Intern not found.");
        }

        _context.InternProfiles.Remove(intern);

        await _context.SaveChangesAsync();

        return NoContent();
    }

    // Manager/Admin can see users with the Intern role.
    [Authorize(Roles = "Manager,Admin")]
    [HttpGet("list")]
    public async System.Threading.Tasks.Task<IActionResult> GetInterns()
    {
        var interns = await _context.UserRoles
            .AsNoTracking()
            .Where(ur => ur.Role.RoleName == "Intern")
            .Select(ur => new
            {
                ur.User.UserId,
                ur.User.FileNo,
                ur.User.FullName,
                ur.User.Email,
                ur.User.IsActive
            })
            .Distinct()
            .OrderBy(x => x.FullName)
            .ToListAsync();

        return Ok(interns);
    }
    // Manager/Admin can view one intern's performance.
    [Authorize(Roles = "Manager,Admin")]
[HttpGet("{userId:int}/performance")]
public async System.Threading.Tasks.Task<IActionResult> GetInternPerformance(
    int userId)
{
    var user = await _context.Users
        .AsNoTracking()
        .FirstOrDefaultAsync(u => u.UserId == userId);

    if (user == null)
    {
        return NotFound(new
        {
            message = "Intern not found."
        });
    }

    var isIntern = await _context.UserRoles
        .AsNoTracking()
        .AnyAsync(ur =>
            ur.UserId == userId &&
            ur.Role.RoleName == "Intern");

    if (!isIntern)
    {
        return BadRequest(new
        {
            message = "This user is not an intern."
        });
    }

    var onsite = await _context.OnsiteAttendances
        .AsNoTracking()
        .Where(a => a.UserId == userId)
        .ToListAsync();

    var online = await _context.OnlineAttendances
        .AsNoTracking()
        .Where(a => a.UserId == userId)
        .ToListAsync();

    var totalRecords =
        onsite.Count + online.Count;

    var presentCount =
        onsite.Count(a => a.AttendanceStatus == "Present") +
        online.Count(a => a.AttendanceStatus == "Present");

    var lateCount =
        onsite.Count(a => a.AttendanceStatus == "Late") +
        online.Count(a => a.AttendanceStatus == "Late");

    var absentCount =
        onsite.Count(a => a.AttendanceStatus == "Absent") +
        online.Count(a => a.AttendanceStatus == "Absent");

    var attendanceRate =
        totalRecords == 0
            ? 0
            : Math.Round(
                ((double)(presentCount + lateCount) / totalRecords) * 100,
                1);

    var tasks = await _context.Tasks
        .AsNoTracking()
        .Where(t =>
            t.AssignedToUserId == userId &&
            !t.IsArchived)
        .ToListAsync();

    var totalTasks = tasks.Count;

    var completedTasks =
        tasks.Count(t => t.Status == "Completed");

    var inProgressTasks =
        tasks.Count(t => t.Status == "In Progress");

    var notStartedTasks =
        tasks.Count(t => t.Status == "Not Started");

    var today = DateOnly.FromDateTime(DateTime.UtcNow);

    var overdueTasks =
        tasks.Count(t =>
            t.DueDate.HasValue &&
            t.DueDate.Value < today &&
            t.Status != "Completed");

    var taskCompletionRate =
        totalTasks == 0
            ? 0
            : Math.Round(
                ((double)completedTasks / totalTasks) * 100,
                1);

    var activeProjects =
        await _context.ProjectMembers
            .AsNoTracking()
            .CountAsync(pm =>
                pm.UserId == userId &&
                pm.LeftAt == null &&
                pm.Project.Status == "Active");

    var reviews = await _context.CodeReviews
        .AsNoTracking()
        .Where(r => r.InternUserId == userId)
        .OrderByDescending(r => r.CreatedAt)
        .ToListAsync();

    var reviewCount = reviews.Count;

    var ratedReviews =
        reviews
            .Where(r => r.Rating.HasValue)
            .Select(r => r.Rating!.Value)
            .ToList();

    decimal? averageRating =
        ratedReviews.Count == 0
            ? null
            : Math.Round(
                ratedReviews.Average(),
                2);

    var latestReview =
        reviews.FirstOrDefault();

    return Ok(new
    {
        Intern = new
        {
            user.UserId,
            user.FileNo,
            user.FullName,
            user.Email
        },

        Attendance = new
        {
            Total = totalRecords,
            Present = presentCount,
            Late = lateCount,
            Absent = absentCount,
            Rate = attendanceRate
        },

        Tasks = new
        {
            Total = totalTasks,
            Completed = completedTasks,
            InProgress = inProgressTasks,
            NotStarted = notStartedTasks,
            Overdue = overdueTasks,
            CompletionRate = taskCompletionRate
        },

        Projects = new
        {
            Active = activeProjects
        },

        Reviews = new
        {
            Total = reviewCount,
            AverageRating = averageRating,

            Latest = latestReview == null
                ? null
                : new
                {
                    latestReview.ReviewId,
                    latestReview.FeatureName,
                    latestReview.Feedback,
                    latestReview.Rating,
                    latestReview.Status,
                    latestReview.ReviewedAt
                }
        }
    });
}
}