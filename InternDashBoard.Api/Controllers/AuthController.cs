using System.Security.Claims;
using InternDashBoard.Api.Data;
using InternDashBoard.Api.Services.Attendance;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using InternDashBoard.Api.Features.AccountSecurity;
using Microsoft.AspNetCore.RateLimiting;

using UserModel = InternDashBoard.Api.Models.User;
using LoginRequestModel = InternDashBoard.Api.Models.LoginRequest;

namespace InternDashBoard.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly InternDashBoardContext _context;
    private readonly IPasswordHasher<UserModel> _passwordHasher;
    private readonly IAttendanceService _attendanceService;
    private readonly IAccountSecurityService
    _accountSecurity;

    public AuthController(
    InternDashBoardContext context,
    IPasswordHasher<UserModel> passwordHasher,
    IAttendanceService attendanceService,
    IAccountSecurityService accountSecurity)
{
    _context = context;
    _passwordHasher = passwordHasher;
    _attendanceService = attendanceService;
    _accountSecurity = accountSecurity;
}
    // POST /api/Auth/login
    [AllowAnonymous]
    [HttpPost("login")]
    public async System.Threading.Tasks.Task<IActionResult> Login(
        LoginRequestModel request)
    {
        if (string.IsNullOrWhiteSpace(request.Password) ||
            (string.IsNullOrWhiteSpace(request.Email) &&
             string.IsNullOrWhiteSpace(request.FileNo)))
        {
            return BadRequest(new
            {
                message = "Email (or FileNo) and password are required."
            });
        }

        UserModel? user;

        if (!string.IsNullOrWhiteSpace(request.FileNo))
        {
            var fileNo = request.FileNo.Trim();

            user = await _context.Users
                .FirstOrDefaultAsync(u =>
                    u.FileNo == fileNo &&
                    u.IsActive);
        }
        else
        {
            var email = request.Email!
                .Trim()
                .ToLowerInvariant();

            user = await _context.Users
                .FirstOrDefaultAsync(u =>
                    u.Email.ToLower() == email &&
                    u.IsActive);
        }

        if (user == null)
        {
            return Unauthorized(new
            {
                message = "Invalid email or password."
            });
        }

        if (string.IsNullOrWhiteSpace(user.PasswordHash))
        {
            return Unauthorized(new
            {
                message = "Invalid email or password."
            });
        }

        var passwordResult =
            _passwordHasher.VerifyHashedPassword(
                user,
                user.PasswordHash,
                request.Password);

        if (passwordResult ==
            PasswordVerificationResult.Failed)
        {
            return Unauthorized(new
            {
                message = "Invalid email or password."
            });
        }

        if (passwordResult ==
            PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.PasswordHash =
                _passwordHasher.HashPassword(
                    user,
                    request.Password);
        }

        // ------------------------------------------------
        // ROLES
        // ------------------------------------------------

        var roles = await _context.UserRoles
            .AsNoTracking()
            .Where(ur => ur.UserId == user.UserId)
            .Select(ur => ur.Role.RoleName)
            .ToListAsync();

        // Only interns must exist in attendance system
        var isIntern = roles.Contains("Intern");

        if (isIntern)
        {
            if (string.IsNullOrWhiteSpace(user.FileNo))
            {
                return Unauthorized(new
                {
                    message =
                        "Your account does not have a FileNo."
                });
            }

            var fileNoExists =
                await _attendanceService
                    .FileNoExistsAsync(user.FileNo);

            if (!fileNoExists)
            {
                return Unauthorized(new
                {
                    message =
                        "Your FileNo was not found in the attendance system."
                });
            }
        }

        // ------------------------------------------------
        // PERMISSIONS
        // ------------------------------------------------

        var permissions = await _context.UserRoles
            .AsNoTracking()
            .Where(ur =>
                ur.UserId == user.UserId)
            .SelectMany(ur =>
                ur.Role.Permissions)
            .Select(p =>
                p.PermissionKey)
            .Distinct()
            .ToListAsync();

        // ------------------------------------------------
        // CLAIMS
        // ------------------------------------------------

        var claims = new List<Claim>
        {
            new Claim(
                ClaimTypes.NameIdentifier,
                user.UserId.ToString()),

            new Claim(
                ClaimTypes.Name,
                user.FullName),

            new Claim(
                ClaimTypes.Email,
                user.Email)
        };

        // Only add FileNo claim when there is one
        if (!string.IsNullOrWhiteSpace(user.FileNo))
        {
            claims.Add(
                new Claim(
                    "FileNo",
                    user.FileNo));
        }

        foreach (var role in roles)
        {
            claims.Add(
                new Claim(
                    ClaimTypes.Role,
                    role));
        }

        foreach (var permission in permissions)
        {
            claims.Add(
                new Claim(
                    "permission",
                    permission));
        }

        // ------------------------------------------------
        // LOGIN COOKIE
        // ------------------------------------------------

        var identity =
            new ClaimsIdentity(
                claims,
                CookieAuthenticationDefaults
                    .AuthenticationScheme);

        var principal =
            new ClaimsPrincipal(identity);

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults
                .AuthenticationScheme,
            principal);

        user.LastLoginAt =
            DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return Ok(new
{
    user.FileNo,
    user.FullName,
    user.Email,
    Roles = roles,
    Permissions = permissions
});
    }

    // GET /api/Auth/me
    [Authorize]
    [HttpGet("me")]
    public IActionResult Me()
    {
        

        var fullName =
            User.FindFirstValue(
                ClaimTypes.Name);

        var email =
            User.FindFirstValue(
                ClaimTypes.Email);

        var fileNo =
            User.FindFirstValue(
                "FileNo");

        var roles =
            User.FindAll(
                ClaimTypes.Role)
            .Select(c => c.Value)
            .ToList();

        var permissions =
            User.FindAll(
                "permission")
            .Select(c => c.Value)
            .ToList();

        return Ok(new
        {
            
            fileNo,
            fullName,
            email,
            roles,
            permissions
        });
    }// POST /api/Auth/forgot-password
[AllowAnonymous]
[EnableRateLimiting("ForgotPassword")]
[HttpPost("forgot-password")]
public async Task<IActionResult> ForgotPassword(
    ForgotPasswordRequest request,
    CancellationToken cancellationToken)
{
    await _accountSecurity
        .RequestPasswordResetAsync(
            request.Email,
            cancellationToken);

    // Always return the same response.
    return Ok(new
    {
        message =
            "If the email is registered, a reset link will be sent."
    });
}

// POST /api/Auth/reset-password
[AllowAnonymous]
[HttpPost("reset-password")]
public async Task<IActionResult> ResetPassword(
    ResetPasswordRequest request,
    CancellationToken cancellationToken)
{
    var result =
        await _accountSecurity
            .ResetPasswordAsync(
                request.Token,
                request.NewPassword,
                request.ConfirmPassword,
                cancellationToken);

    if (!result.Succeeded)
    {
        return BadRequest(new
        {
            message = result.Message
        });
    }

    await HttpContext.SignOutAsync(
        CookieAuthenticationDefaults
            .AuthenticationScheme);

    return Ok(new
    {
        message = result.Message
    });
}

// POST /api/Auth/recover-email
//
// Uses File Number and registered phone number.
// It returns only a masked email address.
[AllowAnonymous]
[EnableRateLimiting("ForgotPassword")]
[HttpPost("recover-email")]
public async Task<IActionResult> RecoverEmail(
    RecoverEmailRequest request,
    CancellationToken cancellationToken)
{
    var result =
        await _accountSecurity
            .RecoverEmailAsync(
                request.FileNo,
                request.Phone,
                cancellationToken);

    return Ok(new
    {
        message = result.Message,
        matched = result.Matched,
        maskedEmail = result.MaskedEmail
    });
}

    // POST /api/Auth/logout
    [Authorize]
    [HttpPost("logout")]
    public async System.Threading.Tasks.Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(
            CookieAuthenticationDefaults
                .AuthenticationScheme);

        return Ok(new
        {
            message = "Logged out successfully."
        });
    }

    
    
}