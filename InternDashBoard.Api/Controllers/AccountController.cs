using System.Security.Claims;
using InternDashBoard.Api.Features.AccountSecurity;
using InternDashBoard.Api.Features.Email;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace InternDashBoard.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class AccountController : ControllerBase
{
    private readonly IAccountSecurityService
        _accountSecurity;

    private readonly EmailOptions _emailOptions;

    public AccountController(
        IAccountSecurityService accountSecurity,
        IOptions<EmailOptions> emailOptions)
    {
        _accountSecurity = accountSecurity;
        _emailOptions = emailOptions.Value;
    }

    [Authorize]
    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword(
        ChangePasswordRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();

        if (!userId.HasValue)
            return Unauthorized();

        var result =
            await _accountSecurity
                .ChangePasswordAsync(
                    userId.Value,
                    request.CurrentPassword,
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

    [Authorize]
    [HttpPost("change-email/request")]
    public async Task<IActionResult>
        RequestEmailChange(
            RequestEmailChangeRequest request,
            CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();

        if (!userId.HasValue)
            return Unauthorized();

        var result =
            await _accountSecurity
                .RequestEmailChangeAsync(
                    userId.Value,
                    request.CurrentPassword,
                    request.NewEmail,
                    cancellationToken);

        if (!result.Succeeded)
        {
            return BadRequest(new
            {
                message = result.Message
            });
        }

        return Ok(new
        {
            message = result.Message
        });
    }

    [AllowAnonymous]
    [HttpGet("change-email/confirm")]
    public async Task<IActionResult>
        ConfirmEmailChange(
            [FromQuery] string token,
            CancellationToken cancellationToken)
    {
        var result =
            await _accountSecurity
                .ConfirmEmailChangeAsync(
                    token,
                    cancellationToken);

        var frontend =
            _emailOptions.DashboardBaseUrl
                .TrimEnd('/');

        if (!result.Succeeded)
        {
            return Redirect(
                $"{frontend}/?emailChange=invalid");
        }

        return Redirect(
            $"{frontend}/?emailChange=success");
    }

    private int? GetCurrentUserId()
    {
        var value = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        return int.TryParse(
            value,
            out var userId)
                ? userId
                : null;
    }
}