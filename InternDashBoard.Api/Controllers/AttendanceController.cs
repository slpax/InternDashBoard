using System.Security.Claims;
using InternDashBoard.Api.Data;
using InternDashBoard.Api.Features.Attendance.Import;
using InternDashBoard.Api.Features.Attendance.Reporting;
using InternDashBoard.Api.Services.Attendance;
using InternDashBoard.Api.Features.Attendance.Sync;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InternDashBoard.Api.Controllers;



[ApiController]
[Route("api/[controller]")]
[Authorize]
public class AttendanceController : ControllerBase
{
    private readonly InternDashBoardContext _context;
    private readonly IAttendanceService _attendanceService;
    private readonly IAttendanceImportService _importService;
    private readonly IAttendanceReportService _reportService;
    private readonly ILogger<AttendanceController> _logger;
    private readonly IAttendanceWebsiteSyncService _websiteSyncService;

    public AttendanceController(
    InternDashBoardContext context,
    IAttendanceService attendanceService,
    IAttendanceImportService importService,
    IAttendanceReportService reportService,
    IAttendanceWebsiteSyncService websiteSyncService,
    ILogger<AttendanceController> logger)
{
    _context = context;
    _attendanceService = attendanceService;
    _importService = importService;
    _reportService = reportService;
    _websiteSyncService = websiteSyncService;
    _logger = logger;
}

    // Logged-in user: their attendance only.
    [HttpGet("me")]
    public async Task<IActionResult> GetMyAttendance()
    {
        var user = await GetCurrentUserAsync();

        if (user == null)
            return Unauthorized();

        if (string.IsNullOrWhiteSpace(user.FileNo))
        {
            return BadRequest(new
            {
                message = "Your account has no File Number."
            });
        }

        var attendance =
            await _attendanceService.GetAttendanceAsync(
                user.FileNo);

        return Ok(attendance);
    }

    // Manager/Admin: selected intern.
    [HttpGet("intern/{userId:int}")]
    [Authorize(Roles = "Manager,Admin")]
    public async Task<IActionResult> GetInternAttendance(
        int userId)
    {
        var user = await _context.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.UserId == userId);

        if (user == null)
            return NotFound(new { message = "Intern not found." });

        if (string.IsNullOrWhiteSpace(user.FileNo))
        {
            return BadRequest(new
            {
                message = "This intern has no File Number."
            });
        }

        var attendance =
            await _attendanceService.GetAttendanceAsync(
                user.FileNo);

        return Ok(attendance);
    }

    // Logged-in user: their weekly summary.
    [HttpGet("summary/me")]
    public async Task<IActionResult> GetMySummary(
        [FromQuery] DateOnly? weekStart,
        CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();

        if (!userId.HasValue)
            return Unauthorized();

        var summary =
            await _reportService.GetWeeklySummaryAsync(
                userId.Value,
                weekStart,
                cancellationToken);

        return Ok(summary);
    }

    // Manager/Admin: selected intern's weekly summary.
    [HttpGet("summary/intern/{userId:int}")]
    [Authorize(Roles = "Manager,Admin")]
    public async Task<IActionResult> GetInternSummary(
        int userId,
        [FromQuery] DateOnly? weekStart,
        CancellationToken cancellationToken)
    {
        var exists = await _context.Users
            .AsNoTracking()
            .AnyAsync(
                user => user.UserId == userId,
                cancellationToken);

        if (!exists)
            return NotFound(new { message = "Intern not found." });

        var summary =
            await _reportService.GetWeeklySummaryAsync(
                userId,
                weekStart,
                cancellationToken);

        return Ok(summary);
    }

    // Manager/Admin uploads official attendance Excel.
    [HttpPost("import-excel")]
[Authorize(Roles = "Manager,Admin")]
[Consumes("multipart/form-data")]
[RequestSizeLimit(5_242_880)]
public async Task<IActionResult> ImportExcel(
    IFormFile file,
    CancellationToken cancellationToken)
{
    // Confirm that a file was selected.
    if (file == null || file.Length == 0)
    {
        return BadRequest(new
        {
            message = "Select an Excel file."
        });
    }

    // Reject files larger than 5 MB.
    if (file.Length > 5_242_880)
    {
        return BadRequest(new
        {
            message = "The Excel file cannot exceed 5 MB."
        });
    }

    // Only modern Excel .xlsx files are accepted.
    var extension =
        Path.GetExtension(file.FileName);

    if (!string.Equals(
            extension,
            ".xlsx",
            StringComparison.OrdinalIgnoreCase))
    {
        return BadRequest(new
        {
            message = "Only .xlsx files are accepted."
        });
    }

    try
    {
        // Read the uploaded file without saving its
        // untrusted filename to the server.
        await using var stream =
            file.OpenReadStream();

        var result =
            await _importService.ImportAsync(
                stream,
                cancellationToken);

        return Ok(result);
    }
    catch (InvalidDataException exception)
    {
        // The Excel structure or values are invalid.
        return BadRequest(new
        {
            message = exception.Message
        });
    }
    catch (Exception exception)
    {
        // Technical details stay in server logs.
        _logger.LogError(
            exception,
            "Attendance Excel import failed.");

        return StatusCode(500, new
        {
            message =
                "The attendance file could not be imported."
        });
    }
}

    [HttpPost("sync-file-numbers")]
    [Authorize(Roles = "Manager,Admin")]
    public async Task<IActionResult> SyncFileNumbers()
    {
        try
        {
            var count =
                await _attendanceService.SyncFileNumbersAsync();

            return Ok(new
            {
                message = "File Numbers synchronized successfully.",
                fileNumbersFound = count,
                syncedAt = DateTime.UtcNow
            });
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "File Number synchronization failed.");

            return StatusCode(503, new
            {
                message = "Could not synchronize File Numbers."
            });
        }
    }
    // Admin manually synchronizes registered interns'
// attendance from the external website.
[HttpPost("sync-attendance")]
[Authorize(Roles = "Admin")]
public async Task<IActionResult> SyncAttendance(
    CancellationToken cancellationToken)
{
    try
    {
        var result =
            await _websiteSyncService
                .SyncRegisteredInternsAsync(
                    cancellationToken);

        return Ok(result);
    }
    catch (InvalidDataException exception)
    {
        _logger.LogWarning(
            exception,
            "The attendance website returned invalid data.");

        return BadRequest(new
        {
            message = exception.Message
        });
    }
    catch (HttpRequestException exception)
    {
        _logger.LogError(
            exception,
            "The attendance website request failed.");

        return StatusCode(503, new
        {
            message =
                "The attendance website is unavailable."
        });
    }
    catch (Exception exception)
    {
        _logger.LogError(
            exception,
            "Attendance synchronization failed.");

        return StatusCode(500, new
        {
            message =
                "Attendance synchronization failed."
        });
    }
}

    private int? GetCurrentUserId()
    {
        var value =
            User.FindFirstValue(ClaimTypes.NameIdentifier);

        return int.TryParse(value, out var userId)
            ? userId
            : null;
    }

    private async Task<Models.User?> GetCurrentUserAsync()
    {
        var userId = GetCurrentUserId();

        if (!userId.HasValue)
            return null;

        return await _context.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(
                user => user.UserId == userId.Value);
    }
}