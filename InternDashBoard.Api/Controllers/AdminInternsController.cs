using InternDashBoard.Api.Data;
using InternDashBoard.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

using UserModel = InternDashBoard.Api.Models.User;

namespace InternDashBoard.Api.Controllers;

[ApiController]
[Route("api/admin/interns")]
[Authorize(Roles = "Admin")]
[Authorize(Policy = "Users.Manage")]
public sealed class AdminInternsController : ControllerBase
{
    private readonly InternDashBoardContext _context;
    private readonly IPasswordHasher<UserModel> _passwordHasher;

    public AdminInternsController(
        InternDashBoardContext context,
        IPasswordHasher<UserModel> passwordHasher)
    {
        _context = context;
        _passwordHasher = passwordHasher;
    }

    // SELECT: returns interns without exposing the internal UserId.
    [HttpGet]
    public async Task<IActionResult> GetInterns(
        CancellationToken cancellationToken)
    {
        var interns = await _context.Users
            .AsNoTracking()
            .Where(user => user.UserRoles.Any(userRole =>
                userRole.Role.RoleName == "Intern"))
            .OrderBy(user => user.FullName)
            .Select(user => new
            {
                user.FileNo,
                user.FullName,
                user.Email,
                user.Phone,
                user.BadgeId,
                user.DepartmentId,
                DepartmentName = user.Department != null
                    ? user.Department.DepartmentName
                    : null,
                user.IsActive,
                user.CreatedAt,
                user.UpdatedAt
            })
            .ToListAsync(cancellationToken);

        return Ok(interns);
    }

    // INSERT: creates an Intern account and hashes its password.
    [HttpPost]
    public async Task<IActionResult> CreateIntern(
        [FromBody] CreateAdminInternRequest request,
        CancellationToken cancellationToken)
    {
        var validationError = ValidateRequest(
            request.FullName,
            request.Email,
            request.FileNo);

        if (validationError != null)
            return BadRequest(new { message = validationError });

        if (string.IsNullOrWhiteSpace(request.Password) ||
            request.Password.Length < 10)
        {
            return BadRequest(new
            {
                message = "Password must contain at least 10 characters."
            });
        }

        var email = NormalizeEmail(request.Email);
        var fileNo = request.FileNo.Trim();

        if (await _context.Users.AnyAsync(user =>
                user.Email.ToLower() == email,
                cancellationToken))
        {
            return Conflict(new
            {
                message = "This email is already used."
            });
        }

        if (await _context.Users.AnyAsync(user =>
                user.FileNo == fileNo,
                cancellationToken))
        {
            return Conflict(new
            {
                message = "This File Number is already registered."
            });
        }

        if (request.DepartmentId.HasValue &&
            !await _context.Departments.AnyAsync(department =>
                department.DepartmentId == request.DepartmentId.Value &&
                department.IsActive,
                cancellationToken))
        {
            return BadRequest(new
            {
                message = "Department does not exist or is inactive."
            });
        }

        var internRole = await _context.Roles
            .FirstOrDefaultAsync(role =>
                role.RoleName == "Intern",
                cancellationToken);

        if (internRole == null)
        {
            return StatusCode(500, new
            {
                message = "The Intern role is not configured."
            });
        }

        await using var transaction = await _context.Database
            .BeginTransactionAsync(cancellationToken);

        var now = DateTime.UtcNow;
        var intern = new UserModel
        {
            FileNo = fileNo,
            FullName = request.FullName.Trim(),
            Email = email,
            Phone = NormalizeOptional(request.Phone),
            BadgeId = NormalizeOptional(request.BadgeId),
            DepartmentId = request.DepartmentId,
            IsActive = request.IsActive,
            CreatedAt = now,
            UpdatedAt = now
        };

        intern.PasswordHash = _passwordHasher.HashPassword(
            intern,
            request.Password);

        _context.Users.Add(intern);
        await _context.SaveChangesAsync(cancellationToken);

        _context.UserRoles.Add(new UserRole
        {
            UserId = intern.UserId,
            RoleId = internRole.RoleId,
            AssignedAt = now
        });

        await _context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return Ok(new
        {
            intern.FileNo,
            intern.FullName,
            intern.Email,
            intern.IsActive
        });
    }

    // UPDATE: FileNo in the route identifies the existing intern.
    [HttpPut("{fileNo}")]
    public async Task<IActionResult> UpdateIntern(
        string fileNo,
        [FromBody] UpdateAdminInternRequest request,
        CancellationToken cancellationToken)
    {
        fileNo = fileNo.Trim();

        var intern = await _context.Users
            .FirstOrDefaultAsync(user =>
                user.FileNo == fileNo &&
                user.UserRoles.Any(userRole =>
                    userRole.Role.RoleName == "Intern"),
                cancellationToken);

        if (intern == null)
            return NotFound(new { message = "Intern not found." });

        var validationError = ValidateRequest(
            request.FullName,
            request.Email,
            request.FileNo);

        if (validationError != null)
            return BadRequest(new { message = validationError });

        var newEmail = NormalizeEmail(request.Email);
        var newFileNo = request.FileNo.Trim();

        if (await _context.Users.AnyAsync(user =>
                user.UserId != intern.UserId &&
                user.Email.ToLower() == newEmail,
                cancellationToken))
        {
            return Conflict(new { message = "This email is already used." });
        }

        if (await _context.Users.AnyAsync(user =>
                user.UserId != intern.UserId &&
                user.FileNo == newFileNo,
                cancellationToken))
        {
            return Conflict(new
            {
                message = "This File Number is already registered."
            });
        }

        intern.FileNo = newFileNo;
        intern.FullName = request.FullName.Trim();
        intern.Email = newEmail;
        intern.Phone = NormalizeOptional(request.Phone);
        intern.BadgeId = NormalizeOptional(request.BadgeId);
        intern.DepartmentId = request.DepartmentId;
        intern.IsActive = request.IsActive;
        intern.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);

        return Ok(new
        {
            intern.FileNo,
            intern.FullName,
            intern.Email,
            intern.IsActive
        });
    }

    // DELETE operation is implemented as a safe soft delete.
    // Attendance, tasks and audit history remain in SQL Server.
    [HttpDelete("{fileNo}")]
    public async Task<IActionResult> DisableIntern(
        string fileNo,
        CancellationToken cancellationToken)
    {
        fileNo = fileNo.Trim();

        var intern = await _context.Users
            .FirstOrDefaultAsync(user =>
                user.FileNo == fileNo &&
                user.UserRoles.Any(userRole =>
                    userRole.Role.RoleName == "Intern"),
                cancellationToken);

        if (intern == null)
            return NotFound(new { message = "Intern not found." });

        if (!intern.IsActive)
            return Ok(new { message = "Intern is already inactive." });

        intern.IsActive = false;
        intern.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);

        return Ok(new
        {
            message = "Intern account disabled successfully.",
            intern.FileNo
        });
    }

    private static string? ValidateRequest(
        string fullName,
        string email,
        string fileNo)
    {
        if (string.IsNullOrWhiteSpace(fullName))
            return "Full Name is required.";

        if (string.IsNullOrWhiteSpace(email) ||
            !email.Contains('@'))
            return "A valid email is required.";

        if (string.IsNullOrWhiteSpace(fileNo) ||
            !fileNo.Trim().All(char.IsDigit))
            return "File Number must contain numbers only.";

        return null;
    }

    private static string NormalizeEmail(string value) =>
        value.Trim().ToLowerInvariant();

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value)
            ? null
            : value.Trim();
}

public sealed record CreateAdminInternRequest(
    string FullName,
    string Email,
    string Password,
    string FileNo,
    string? Phone,
    string? BadgeId,
    int? DepartmentId,
    bool IsActive = true
);

public sealed record UpdateAdminInternRequest(
    string FullName,
    string Email,
    string FileNo,
    string? Phone,
    string? BadgeId,
    int? DepartmentId,
    bool IsActive
);
