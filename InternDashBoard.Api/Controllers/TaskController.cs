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
public class TasksController : ControllerBase
{
    private readonly InternDashBoardContext _context;

    public TasksController(InternDashBoardContext context)
    {
        _context = context;
    }

    // Intern sees only their own tasks.
    [HttpGet("me")]
    public async System.Threading.Tasks.Task<IActionResult> GetMyTasks()
    {
        // Gets logged-in UserId.
        var userIdValue =
            User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!int.TryParse(userIdValue, out var userId))
        {
            return Unauthorized();
        }

        // Gets tasks assigned to this user.
        var tasks = await _context.Tasks
            .AsNoTracking()
            .Where(t =>
                t.AssignedToUserId == userId &&
                !t.IsArchived)
            .OrderBy(t => t.DueDate)
            .Select(t => new
            {
                t.TaskId,
                t.Title,
                t.Description,
                t.TechStack,
                t.Status,
                t.Priority,
                t.StartDate,
                t.DueDate,
                t.CompletedAt,
                t.ProjectId
            })
            .ToListAsync();

        return Ok(tasks);
    }

    

    // Manager/Admin sees one intern's tasks.
    [Authorize(Roles = "Manager,Admin")]
    [HttpGet("intern/{userId:int}")]
    public async System.Threading.Tasks.Task<IActionResult> GetInternTasks(
        int userId)
    {
        // Checks the user exists.
        var userExists = await _context.Users
            .AnyAsync(u => u.UserId == userId);

        if (!userExists)
        {
            return NotFound(new
            {
                message = "User not found."
            });
        }

        // Gets tasks assigned to that user.
        var tasks = await _context.Tasks
            .AsNoTracking()
            .Where(t =>
                t.AssignedToUserId == userId &&
                !t.IsArchived)
            .OrderBy(t => t.DueDate)
            .Select(t => new
            {
                t.TaskId,
                t.Title,
                t.Description,
                t.TechStack,
                t.Status,
                t.Priority,
                t.StartDate,
                t.DueDate,
                t.CompletedAt,
                t.ProjectId
            })
            .ToListAsync();

        return Ok(tasks);
    }

    // Manager/Admin creates a task.
    [Authorize(Roles = "Manager,Admin")]
    [HttpPost]
    public async System.Threading.Tasks.Task<IActionResult> CreateTask(
        CreateTaskRequest request)
    {
        // Gets the manager/admin UserId.
        var createdByValue =
            User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!int.TryParse(createdByValue, out var createdByUserId))
        {
            return Unauthorized();
        }

        // Checks assigned user exists.
        var assignedUserExists = await _context.Users
            .AnyAsync(u =>
                u.UserId == request.AssignedToUserId);

        if (!assignedUserExists)
        {
            return BadRequest(new
            {
                message = "Assigned user does not exist."
            });
        }

        // Checks project when one is provided.
if (request.ProjectId.HasValue)
{
    var projectExists = await _context.Projects
        .AnyAsync(p =>
            p.ProjectId == request.ProjectId.Value);

    if (!projectExists)
    {
        return BadRequest(new
        {
            message = "Project does not exist."
        });
    }

    // Assigned user must be an active project member.
    var isProjectMember =
        await _context.ProjectMembers.AnyAsync(pm =>
            pm.ProjectId == request.ProjectId.Value &&
            pm.UserId == request.AssignedToUserId &&
            pm.LeftAt == null);

    if (!isProjectMember)
    {
        return BadRequest(new
        {
            message =
                "Assigned user is not a member of this project."
        });
    }
}

        // If task belongs to a project,
// the assigned user must be a project member.
if (request.ProjectId.HasValue)
{
    var isProjectMember = await _context.ProjectMembers
        .AnyAsync(pm =>
            pm.ProjectId == request.ProjectId.Value &&
            pm.UserId == request.AssignedToUserId &&
            pm.LeftAt == null);

    if (!isProjectMember)
    {
        return BadRequest(new
        {
            message = "Assigned user is not a member of this project."
        });
    }
}

        // Creates the task.
        var task = new InternDashBoard.Api.Models.Task
{
    Title = request.Title,
    Description = request.Description,
    CreatedByUserId = createdByUserId,
    AssignedToUserId = request.AssignedToUserId,
    ProjectId = request.ProjectId,
    TechStack = request.TechStack,
    Status = "Not Started",
    Priority = request.Priority,
    StartDate = request.StartDate,
    DueDate = request.DueDate,
    IsArchived = false,
    CreatedAt = DateTime.UtcNow,
    UpdatedAt = DateTime.UtcNow
};

        _context.Tasks.Add(task);

        await _context.SaveChangesAsync();

        return Ok(new
        {
            task.TaskId,
            task.Title,
            task.AssignedToUserId,
            task.Status,
            task.Priority,
            task.DueDate
        });
    }

    // Intern can update the status of their own task.
// Updates task status and saves the change history.
[HttpPut("{id:int}/status")]
public async System.Threading.Tasks.Task<IActionResult> UpdateTaskStatus(
    int id,
    UpdateTaskStatusRequest request)
{
    // Gets logged-in UserId.
    var userIdValue =
        User.FindFirstValue(ClaimTypes.NameIdentifier);

    if (!int.TryParse(userIdValue, out var userId))
    {
        return Unauthorized();
    }

    // Finds the task.
    var task = await _context.Tasks
        .FirstOrDefaultAsync(t => t.TaskId == id);

    if (task == null)
    {
        return NotFound(new
        {
            message = "Task not found."
        });
    }

    // Intern can update only their own task.
    var isManagerOrAdmin =
        User.IsInRole("Manager") ||
        User.IsInRole("Admin");

    if (task.AssignedToUserId != userId &&
        !isManagerOrAdmin)
    {
        return Forbid();
    }

    // Allowed task statuses.
    var allowedStatuses = new[]
    {
        "Not Started",
        "In Progress",
        "Completed"
    };

    if (!allowedStatuses.Contains(request.Status))
    {
        return BadRequest(new
        {
            message =
                "Status must be Not Started, In Progress, or Completed."
        });
    }

    // Saves old status before changing it.
    var oldStatus = task.Status;

    // Updates task status.
    task.Status = request.Status;
    task.UpdatedAt = DateTime.UtcNow;

    // Saves completion time.
    task.CompletedAt =
        request.Status == "Completed"
            ? DateTime.UtcNow
            : null;

    // Creates status history record.
    var history = new InternDashBoard.Api.Models.TaskStatusHistory
    {
        TaskId = task.TaskId,
        ChangedByUserId = userId,
        OldStatus = oldStatus,
        NewStatus = request.Status,
        ChangedAt = DateTime.UtcNow
    };

    _context.TaskStatusHistories.Add(history);

    // Saves task and history together.
    await _context.SaveChangesAsync();

    return Ok(new
    {
        task.TaskId,
        task.Title,
        OldStatus = oldStatus,
        NewStatus = task.Status,
        task.CompletedAt
    });
}
// Gets status history for one task.
[HttpGet("{id:int}/history")]
public async System.Threading.Tasks.Task<IActionResult>
    GetTaskHistory(int id)
{
    var task = await _context.Tasks
        .AsNoTracking()
        .FirstOrDefaultAsync(t =>
            t.TaskId == id);

    if (task == null)
    {
        return NotFound(new
        {
            message = "Task not found."
        });
    }

    // Intern can only see their own task history.
    var userIdValue =
        User.FindFirstValue(
            System.Security.Claims.ClaimTypes.NameIdentifier);

    if (!int.TryParse(userIdValue, out var userId))
    {
        return Unauthorized();
    }

    var managerOrAdmin =
        User.IsInRole("Manager") ||
        User.IsInRole("Admin");

    if (task.AssignedToUserId != userId &&
        !managerOrAdmin)
    {
        return Forbid();
    }

    var history = await _context.TaskStatusHistories
        .AsNoTracking()
        .Where(h => h.TaskId == id)
        .OrderByDescending(h => h.ChangedAt)
        .Select(h => new
        {
            h.HistoryId,
            h.OldStatus,
            h.NewStatus,
            h.ChangedAt,
            h.ChangedByUserId,

            ChangedBy =
                h.ChangedByUser.FullName
        })
        .ToListAsync();

    return Ok(history);
}
}