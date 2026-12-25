using InternDashBoard.Api.Data;
using InternDashBoard.Api.Features.Users.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

using UserModel = InternDashBoard.Api.Models.User;

namespace InternDashBoard.Api.Controllers;

[ApiController]
[Route("api/admin/users")]
[Authorize(Roles = "Admin")]
public sealed class AdminUsersController : ControllerBase
{
    private readonly InternDashBoardContext _context;
    private readonly IPasswordHasher<UserModel> _passwordHasher;
    private readonly ILogger<AdminUsersController> _logger;

    public AdminUsersController(
        InternDashBoardContext context,
        IPasswordHasher<UserModel> passwordHasher,
        ILogger<AdminUsersController> logger)
    {
        _context = context;
        _passwordHasher = passwordHasher;
        _logger = logger;
    }

    // POST /api/admin/users/1002/reset-credentials
    //
    // Only an authenticated Admin can call this endpoint.
    // The password is hashed before it is stored.
    [HttpPost("{userId:int}/reset-credentials")]
    public async Task<IActionResult> ResetCredentials(
        int userId,
        AdminResetCredentialsRequest request,
        CancellationToken cancellationToken)
    {
        var user = await _context.Users
            .FirstOrDefaultAsync(
                existingUser =>
                    existingUser.UserId == userId,
                cancellationToken);

        if (user == null)
        {
            return NotFound(new
            {
                message = "User not found."
            });
        }

        var normalizedEmail = request.Email
            .Trim()
            .ToLowerInvariant();

        // Prevent two accounts from using the same email.
        var emailAlreadyUsed = await _context.Users
            .AsNoTracking()
            .AnyAsync(
                existingUser =>
                    existingUser.UserId != userId &&
                    existingUser.Email.ToLower() ==
                        normalizedEmail,
                cancellationToken);

        if (emailAlreadyUsed)
        {
            return Conflict(new
            {
                message =
                    "Another account already uses this email."
            });
        }

        // Apply a basic strong-password policy.
        var password = request.NewPassword;

        var passwordIsStrong =
            password.Length >= 12 &&
            password.Any(char.IsUpper) &&
            password.Any(char.IsLower) &&
            password.Any(char.IsDigit) &&
            password.Any(character =>
                !char.IsLetterOrDigit(character));

        if (!passwordIsStrong)
        {
            return BadRequest(new
            {
                message =
                    "Password must contain at least 12 characters, " +
                    "including uppercase, lowercase, a number, " +
                    "and a special character."
            });
        }

        user.Email = normalizedEmail;

        // Only the secure hash is stored in SQL Server.
        user.PasswordHash =
            _passwordHasher.HashPassword(
                user,
                password);

        user.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync(
            cancellationToken);

        // Never log or return the password.
        _logger.LogInformation(
            "Admin reset credentials for UserId {UserId}.",
            user.UserId);

        return Ok(new
        {
            message = "Credentials reset successfully.",
            user.UserId,
            user.FileNo,
            user.FullName,
            user.Email
        });
    }
}