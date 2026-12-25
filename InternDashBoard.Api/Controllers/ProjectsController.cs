using InternDashBoard.Api.Data;
using InternDashBoard.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InternDashBoard.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ProjectsController : ControllerBase
{
    private readonly InternDashBoardContext _context;

    public ProjectsController(InternDashBoardContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async System.Threading.Tasks.Task<IActionResult> GetProjects()
    {
        var projects = await _context.Projects
            .AsNoTracking()
            .OrderByDescending(p => p.CreatedAt)
            .Select(p => new
            {
                p.ProjectId,
                p.ProjectName,
                p.Description,
                p.DepartmentId,
                p.ManagerUserId,
                ManagerName = p.ManagerUser != null
                    ? p.ManagerUser.FullName
                    : null,
                p.Status,
                p.StartDate,
                p.EndDate
            })
            .ToListAsync();

        return Ok(projects);
    }

    [HttpGet("{id:int}")]
    public async System.Threading.Tasks.Task<IActionResult> GetProject(int id)
    {
        var project = await _context.Projects
            .AsNoTracking()
            .Where(p => p.ProjectId == id)
            .Select(p => new
            {
                p.ProjectId,
                p.ProjectName,
                p.Description,
                p.DepartmentId,
                p.ManagerUserId,

                ManagerName = p.ManagerUser != null
                    ? p.ManagerUser.FullName
                    : null,

                p.Status,
                p.StartDate,
                p.EndDate,

                Members = p.ProjectMembers
                    .Where(m => m.LeftAt == null)
                    .Select(m => new
                    {
                        m.UserId,
                        m.User.FullName,
                        m.ProjectRole,
                        m.JoinedAt
                    }),

                Tasks = p.Tasks
                    .Where(t => !t.IsArchived)
                    .Select(t => new
                    {
                        t.TaskId,
                        t.Title,
                        t.Status,
                        t.Priority,
                        t.AssignedToUserId,
                        t.DueDate
                    })
            })
            .FirstOrDefaultAsync();

        if (project == null)
        {
            return NotFound(new
            {
                message = "Project not found."
            });
        }

        return Ok(project);
    }

    [Authorize(Roles = "Manager,Admin")]
    [HttpPost]
    public async System.Threading.Tasks.Task<IActionResult> CreateProject(
        CreateProjectRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.ProjectName))
        {
            return BadRequest(new
            {
                message = "Project name is required."
            });
        }

        if (request.ManagerUserId.HasValue)
        {
            var managerExists = await _context.Users
                .AnyAsync(u =>
                    u.UserId == request.ManagerUserId.Value);

            if (!managerExists)
            {
                return BadRequest(new
                {
                    message = "Manager user does not exist."
                });
            }
        }

        if (request.DepartmentId.HasValue)
        {
            var departmentExists = await _context.Departments
                .AnyAsync(d =>
                    d.DepartmentId ==
                    request.DepartmentId.Value);

            if (!departmentExists)
            {
                return BadRequest(new
                {
                    message = "Department does not exist."
                });
            }
        }

        if (request.StartDate.HasValue &&
            request.EndDate.HasValue &&
            request.EndDate < request.StartDate)
        {
            return BadRequest(new
            {
                message =
                    "Project end date cannot be before start date."
            });
        }

        var project = new Project
        {
            ProjectName = request.ProjectName.Trim(),
            Description = request.Description,
            DepartmentId = request.DepartmentId,
            ManagerUserId = request.ManagerUserId,
            Status = request.Status,
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _context.Projects.Add(project);

        await _context.SaveChangesAsync();

        return Ok(new
        {
            project.ProjectId,
            project.ProjectName,
            project.Status
        });
    }

    [Authorize(Roles = "Manager,Admin")]
    [HttpPost("{projectId:int}/members")]
    public async System.Threading.Tasks.Task<IActionResult> AddProjectMember(
        int projectId,
        AddProjectMemberRequest request)
    {
        var projectExists = await _context.Projects
            .AnyAsync(p =>
                p.ProjectId == projectId);

        if (!projectExists)
        {
            return NotFound(new
            {
                message = "Project not found."
            });
        }

        var userExists = await _context.Users
            .AnyAsync(u =>
                u.UserId == request.UserId);

        if (!userExists)
        {
            return BadRequest(new
            {
                message = "User does not exist."
            });
        }

        var alreadyMember =
            await _context.ProjectMembers
                .AnyAsync(pm =>
                    pm.ProjectId == projectId &&
                    pm.UserId == request.UserId &&
                    pm.LeftAt == null);

        if (alreadyMember)
        {
            return BadRequest(new
            {
                message =
                    "User is already a project member."
            });
        }

        var member = new ProjectMember
        {
            ProjectId = projectId,
            UserId = request.UserId,
            ProjectRole = request.ProjectRole,
            JoinedAt = DateTime.UtcNow,
            LeftAt = null
        };

        _context.ProjectMembers.Add(member);

        await _context.SaveChangesAsync();

        return Ok(new
        {
            member.ProjectId,
            member.UserId,
            member.ProjectRole,
            member.JoinedAt
        });
    }

    [Authorize(Roles = "Manager,Admin")]
    [HttpPut("{projectId:int}/members/{userId:int}/leave")]
    public async System.Threading.Tasks.Task<IActionResult> RemoveProjectMember(
        int projectId,
        int userId)
    {
        var member = await _context.ProjectMembers
            .FirstOrDefaultAsync(pm =>
                pm.ProjectId == projectId &&
                pm.UserId == userId &&
                pm.LeftAt == null);

        if (member == null)
        {
            return NotFound(new
            {
                message =
                    "Active project member not found."
            });
        }

        member.LeftAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return Ok(new
        {
            message = "Member removed from project.",
            member.ProjectId,
            member.UserId,
            member.LeftAt
        });
    }

    [Authorize(Roles = "Manager,Admin")]
    [HttpGet("{projectId:int}/members/history")]
    public async System.Threading.Tasks.Task<IActionResult> GetMemberHistory(
        int projectId)
    {
        var projectExists = await _context.Projects
            .AnyAsync(p =>
                p.ProjectId == projectId);

        if (!projectExists)
        {
            return NotFound(new
            {
                message = "Project not found."
            });
        }

        var history = await _context.ProjectMembers
            .AsNoTracking()
            .Where(pm =>
                pm.ProjectId == projectId)
            .OrderBy(pm => pm.JoinedAt)
            .Select(pm => new
            {
                pm.UserId,
                pm.User.FullName,
                pm.ProjectRole,
                pm.JoinedAt,
                pm.LeftAt,
                IsActive = pm.LeftAt == null
            })
            .ToListAsync();

        return Ok(history);
    }

    [Authorize(Roles = "Manager,Admin")]
    [HttpPut("{id:int}/status")]
    public async System.Threading.Tasks.Task<IActionResult> UpdateProjectStatus(
        int id,
        UpdateProjectStatusRequest request)
    {
        var project = await _context.Projects
            .FirstOrDefaultAsync(p =>
                p.ProjectId == id);

        if (project == null)
        {
            return NotFound(new
            {
                message = "Project not found."
            });
        }

        var allowedStatuses = new[]
        {
            "Planned",
            "Active",
            "On Hold",
            "Completed",
            "Cancelled"
        };

        if (!allowedStatuses.Contains(request.Status))
        {
            return BadRequest(new
            {
                message = "Invalid project status."
            });
        }

        project.Status = request.Status;
        project.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return Ok(new
        {
            project.ProjectId,
            project.ProjectName,
            project.Status
        });
    }
}