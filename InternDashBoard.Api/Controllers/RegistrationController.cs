using InternDashBoard.Api.Data;
using InternDashBoard.Api.Models;
using InternDashBoard.Api.Services.Attendance;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InternDashBoard.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class RegistrationController : ControllerBase
{
    private readonly IAttendanceService _attendanceService;
    private readonly InternDashBoardContext _context;
    private readonly IPasswordHasher<User> _passwordHasher;

    public RegistrationController(
        IAttendanceService attendanceService,
        InternDashBoardContext context,
        IPasswordHasher<User> passwordHasher)
    {
        _attendanceService = attendanceService;
        _context = context;
        _passwordHasher = passwordHasher;
    }

    [AllowAnonymous]
    [HttpPost("check-fileno")]
    public async System.Threading.Tasks.Task<IActionResult>
        CheckFileNo(CheckFileNoRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.FileNo))
        {
            return BadRequest(new
            {
                eligible = false,
                message = "File number is required."
            });
        }

        var fileNo = request.FileNo.Trim();

        var alreadyRegistered = await _context.Users
            .AsNoTracking()
            .AnyAsync(u => u.FileNo == fileNo);

        if (alreadyRegistered)
        {
            return Ok(new
            {
                eligible = true,
                alreadyRegistered = true,
                message = "This file number already has an account."
            });
        }

        try
        {
            var exists = await _attendanceService
                .FileNoExistsAsync(fileNo);

            if (!exists)
            {
                return Ok(new
                {
                    eligible = false,
                    alreadyRegistered = false,
                    message =
                        "File number was not found in the attendance system."
                });
            }

            return Ok(new
            {
                eligible = true,
                alreadyRegistered = false,
                message =
                    "File number found. You can continue registration."
            });
        }
        catch
        {
            return StatusCode(503, new
            {
                eligible = false,
                message =
                    "Attendance system is currently unavailable."
            });
        }
    }

    [AllowAnonymous]
    [HttpPost("register")]
    public async System.Threading.Tasks.Task<IActionResult>
        Register(RegisterInternRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.FileNo))
            return BadRequest(new { message = "File number is required." });

        if (string.IsNullOrWhiteSpace(request.FullName))
            return BadRequest(new { message = "Full name is required." });

        if (string.IsNullOrWhiteSpace(request.Email))
            return BadRequest(new { message = "Email is required." });

        if (string.IsNullOrWhiteSpace(request.Password) ||
            request.Password.Length < 8)
        {
            return BadRequest(new
            {
                message = "Password must be at least 8 characters."
            });
        }

        var fileNo = request.FileNo.Trim();
        var email = request.Email.Trim();

        var fileNoAlreadyUsed = await _context.Users
            .AnyAsync(u => u.FileNo == fileNo);

        if (fileNoAlreadyUsed)
        {
            return BadRequest(new
            {
                message = "This file number already has an account."
            });
        }

        var emailAlreadyUsed = await _context.Users
            .AnyAsync(u => u.Email == email);

        if (emailAlreadyUsed)
        {
            return BadRequest(new
            {
                message = "This email already has an account."
            });
        }

        bool fileNoExists;

        try
        {
            fileNoExists = await _attendanceService
                .FileNoExistsAsync(fileNo);
        }
        catch
        {
            return StatusCode(503, new
            {
                message =
                    "Attendance system is currently unavailable."
            });
        }

        if (!fileNoExists)
        {
            return BadRequest(new
            {
                message =
                    "File number was not found in the attendance system."
            });
        }

        var internRole = await _context.Roles
            .FirstOrDefaultAsync(r =>
                r.RoleName == "Intern");

        if (internRole == null)
        {
            return StatusCode(500, new
            {
                message = "Intern role is not configured."
            });
        }

        var now = DateTime.UtcNow;

        var user = new User
        {
            FileNo = fileNo,
            FullName = request.FullName.Trim(),
            Email = email,
            Phone = string.IsNullOrWhiteSpace(request.Phone)
                ? null
                : request.Phone.Trim(),
            BadgeId = null,
            DepartmentId = null,
            IsActive = true,
            LastLoginAt = null,
            CreatedAt = now,
            UpdatedAt = now
        };

        user.PasswordHash =
            _passwordHasher.HashPassword(
                user,
                request.Password);

        await using var transaction =
            await _context.Database.BeginTransactionAsync();

        try
        {
            _context.Users.Add(user);

            await _context.SaveChangesAsync();

            var userRole = new UserRole
            {
                UserId = user.UserId,
                RoleId = internRole.RoleId
            };

            _context.UserRoles.Add(userRole);

            await _context.SaveChangesAsync();

            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();

            return StatusCode(500, new
            {
                message = "Account could not be created."
            });
        }

        return Ok(new
        {
            message = "Account created successfully.",
            user.UserId,
            user.FileNo,
            user.FullName,
            user.Email,
            user.Phone,
            Role = "Intern"
        });
    }
}