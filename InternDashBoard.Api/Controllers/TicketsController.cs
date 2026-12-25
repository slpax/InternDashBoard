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
public class TicketsController : ControllerBase
{
    private readonly InternDashBoardContext _context;

    public TicketsController(InternDashBoardContext context)
    {
        _context = context;
    }


    // Creates a ticket for the logged-in user.
    [HttpPost]
    public async System.Threading.Tasks.Task<IActionResult> CreateTicket(
        CreateTicketRequest request)
    {
        var userIdValue = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (!int.TryParse(userIdValue, out var userId))
            return Unauthorized();

        if (string.IsNullOrWhiteSpace(request.Title))
        {
            return BadRequest(new
            {
                message = "Title is required."
            });
        }

        if (string.IsNullOrWhiteSpace(request.Description))
        {
            return BadRequest(new
            {
                message = "Description is required."
            });
        }

        var allowedPriorities = new[]
        {
            "Low",
            "Medium",
            "High",
            "Urgent"
        };

        if (!allowedPriorities.Contains(request.Priority))
        {
            return BadRequest(new
            {
                message =
                    "Priority must be Low, Medium, High, or Urgent."
            });
        }

        // Checks optional category.
        if (request.CategoryId.HasValue)
        {
            var categoryExists =
                await _context.TicketCategories
                    .AnyAsync(c =>
                        c.CategoryId ==
                        request.CategoryId.Value);

            if (!categoryExists)
            {
                return BadRequest(new
                {
                    message =
                        "Ticket category does not exist."
                });
            }
        }

        // Generates readable ticket number.
        var ticketNumber =
            $"TKT-{DateTime.UtcNow:yyyyMMddHHmmss}-{userId}";

        var ticket = new Ticket
        {
            TicketNumber = ticketNumber,
            CreatedByUserId = userId,
            AssignedToUserId = null,
            CategoryId = request.CategoryId,
            Title = request.Title.Trim(),
            Description = request.Description.Trim(),
            Priority = request.Priority,
            Status = "Open",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            ResolvedAt = null,
            ClosedAt = null
        };

        _context.Tickets.Add(ticket);

        await _context.SaveChangesAsync();

        return Ok(new
        {
            ticket.TicketId,
            ticket.TicketNumber,
            ticket.Title,
            ticket.Priority,
            ticket.Status,
            ticket.CreatedAt
        });
    }


    // Logged-in user sees their own tickets.
    [HttpGet("me")]
    public async System.Threading.Tasks.Task<IActionResult> GetMyTickets()
    {
        var userIdValue = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (!int.TryParse(userIdValue, out var userId))
            return Unauthorized();

        var tickets = await _context.Tickets
            .AsNoTracking()
            .Where(t => t.CreatedByUserId == userId)
            .OrderByDescending(t => t.CreatedAt)
            .Select(t => new
            {
                t.TicketId,
                t.TicketNumber,
                t.Title,
                t.Priority,
                t.Status,
                t.AssignedToUserId,

                AssignedTo =
                    t.AssignedToUser != null
                        ? t.AssignedToUser.FullName
                        : null,

                t.CreatedAt,
                t.UpdatedAt,
                t.ResolvedAt,
                t.ClosedAt
            })
            .ToListAsync();

        return Ok(tickets);
    }


    // Manager/Admin sees all tickets.
    [Authorize(Roles = "Manager,Admin")]
    [HttpGet]
    public async System.Threading.Tasks.Task<IActionResult> GetTickets()
    {
        var tickets = await _context.Tickets
            .AsNoTracking()
            .OrderByDescending(t => t.CreatedAt)
            .Select(t => new
            {
                t.TicketId,
                t.TicketNumber,

                t.CreatedByUserId,
                CreatedBy =
                    t.CreatedByUser.FullName,

                t.AssignedToUserId,
                AssignedTo =
                    t.AssignedToUser != null
                        ? t.AssignedToUser.FullName
                        : null,

                t.CategoryId,
                CategoryName =
                    t.Category != null
                        ? t.Category.CategoryName
                        : null,

                t.Title,
                t.Priority,
                t.Status,
                t.CreatedAt,
                t.UpdatedAt
            })
            .ToListAsync();

        return Ok(tickets);
    }


    // Gets one ticket with comments.
    [HttpGet("{id:int}")]
    public async System.Threading.Tasks.Task<IActionResult> GetTicket(int id)
    {
        var userIdValue = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (!int.TryParse(userIdValue, out var userId))
            return Unauthorized();

        var ticket = await _context.Tickets
            .AsNoTracking()
            .Where(t => t.TicketId == id)
            .Select(t => new
            {
                t.TicketId,
                t.TicketNumber,

                t.CreatedByUserId,
                CreatedBy =
                    t.CreatedByUser.FullName,

                t.AssignedToUserId,
                AssignedTo =
                    t.AssignedToUser != null
                        ? t.AssignedToUser.FullName
                        : null,

                t.CategoryId,
                CategoryName =
                    t.Category != null
                        ? t.Category.CategoryName
                        : null,

                t.Title,
                t.Description,
                t.Priority,
                t.Status,
                t.CreatedAt,
                t.UpdatedAt,
                t.ResolvedAt,
                t.ClosedAt,

                Comments = t.TicketComments
                    .OrderBy(c => c.CreatedAt)
                    .Select(c => new
                    {
                        c.CommentId,
                        c.UserId,
                        UserName = c.User.FullName,
                        c.Body,
                        c.CreatedAt,
                        c.UpdatedAt
                    })
            })
            .FirstOrDefaultAsync();

        if (ticket == null)
        {
            return NotFound(new
            {
                message = "Ticket not found."
            });
        }

        var managerOrAdmin =
            User.IsInRole("Manager") ||
            User.IsInRole("Admin");

        // Normal users can only view their own ticket.
        if (ticket.CreatedByUserId != userId &&
            !managerOrAdmin)
        {
            return Forbid();
        }

        return Ok(ticket);
    }


    // Adds a comment to a ticket.
    [HttpPost("{id:int}/comments")]
    public async System.Threading.Tasks.Task<IActionResult> AddComment(
        int id,
        AddTicketCommentRequest request)
    {
        var userIdValue = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (!int.TryParse(userIdValue, out var userId))
            return Unauthorized();

        if (string.IsNullOrWhiteSpace(request.Body))
        {
            return BadRequest(new
            {
                message = "Comment cannot be empty."
            });
        }

        var ticket = await _context.Tickets
            .FirstOrDefaultAsync(t => t.TicketId == id);

        if (ticket == null)
        {
            return NotFound(new
            {
                message = "Ticket not found."
            });
        }

        var managerOrAdmin =
            User.IsInRole("Manager") ||
            User.IsInRole("Admin");

        if (ticket.CreatedByUserId != userId &&
            !managerOrAdmin)
        {
            return Forbid();
        }

        var comment = new TicketComment
        {
            TicketId = id,
            UserId = userId,
            Body = request.Body.Trim(),
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _context.TicketComments.Add(comment);

        ticket.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return Ok(new
        {
            comment.CommentId,
            comment.TicketId,
            comment.UserId,
            comment.Body,
            comment.CreatedAt
        });
    }


    // Manager/Admin updates ticket status and assignment.
    [Authorize(Roles = "Manager,Admin")]
    [HttpPut("{id:int}/status")]
    public async System.Threading.Tasks.Task<IActionResult>
        UpdateTicketStatus(
            int id,
            UpdateTicketStatusRequest request)
    {
        var userIdValue = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (!int.TryParse(userIdValue, out var changedByUserId))
            return Unauthorized();

        var ticket = await _context.Tickets
            .FirstOrDefaultAsync(t => t.TicketId == id);

        if (ticket == null)
        {
            return NotFound(new
            {
                message = "Ticket not found."
            });
        }

        var allowedStatuses = new[]
        {
            "Open",
            "In Progress",
            "Resolved",
            "Closed"
        };

        if (!allowedStatuses.Contains(request.Status))
        {
            return BadRequest(new
            {
                message =
                    "Status must be Open, In Progress, Resolved, or Closed."
            });
        }

        // Checks optional assignee.
        if (request.AssignedToUserId.HasValue)
        {
            var userExists =
                await _context.Users.AnyAsync(u =>
                    u.UserId ==
                    request.AssignedToUserId.Value);

            if (!userExists)
            {
                return BadRequest(new
                {
                    message =
                        "Assigned user does not exist."
                });
            }
        }

        var oldStatus = ticket.Status;

        ticket.Status = request.Status;
        ticket.AssignedToUserId =
            request.AssignedToUserId;
        ticket.UpdatedAt = DateTime.UtcNow;

        if (request.Status == "Resolved")
        {
            ticket.ResolvedAt =
                ticket.ResolvedAt ??
                DateTime.UtcNow;

            ticket.ClosedAt = null;
        }
        else if (request.Status == "Closed")
        {
            ticket.ClosedAt =
                ticket.ClosedAt ??
                DateTime.UtcNow;

            ticket.ResolvedAt =
                ticket.ResolvedAt ??
                DateTime.UtcNow;
        }
        else
        {
            ticket.ResolvedAt = null;
            ticket.ClosedAt = null;
        }

        // Saves status history only when status changed.
        if (oldStatus != request.Status)
        {
            var history = new TicketStatusHistory
            {
                TicketId = ticket.TicketId,
                ChangedByUserId = changedByUserId,
                OldStatus = oldStatus,
                NewStatus = request.Status,
                ChangedAt = DateTime.UtcNow
            };

            _context.TicketStatusHistories.Add(history);
        }

        await _context.SaveChangesAsync();

        return Ok(new
        {
            ticket.TicketId,
            ticket.TicketNumber,
            OldStatus = oldStatus,
            NewStatus = ticket.Status,
            ticket.AssignedToUserId,
            ticket.ResolvedAt,
            ticket.ClosedAt
        });
    }


    // Gets ticket status history.
    [HttpGet("{id:int}/history")]
    public async System.Threading.Tasks.Task<IActionResult>
        GetTicketHistory(int id)
    {
        var userIdValue = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (!int.TryParse(userIdValue, out var userId))
            return Unauthorized();

        var ticket = await _context.Tickets
            .AsNoTracking()
            .FirstOrDefaultAsync(t =>
                t.TicketId == id);

        if (ticket == null)
        {
            return NotFound(new
            {
                message = "Ticket not found."
            });
        }

        var managerOrAdmin =
            User.IsInRole("Manager") ||
            User.IsInRole("Admin");

        if (ticket.CreatedByUserId != userId &&
            !managerOrAdmin)
        {
            return Forbid();
        }

        var history =
            await _context.TicketStatusHistories
                .AsNoTracking()
                .Where(h => h.TicketId == id)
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
