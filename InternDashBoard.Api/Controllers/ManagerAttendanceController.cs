using InternDashBoard.Api.Features.Attendance.Manager;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InternDashBoard.Api.Controllers;

[ApiController]
[Route("api/Attendance/manager")]
[Authorize(Roles = "Manager,Admin")]
public sealed class ManagerAttendanceController
    : ControllerBase
{
    private readonly IManagerAttendanceReportService
        _reportService;

    private readonly IManagerAttendanceExcelExporter
        _excelExporter;

    public ManagerAttendanceController(
        IManagerAttendanceReportService reportService,
        IManagerAttendanceExcelExporter excelExporter)
    {
        _reportService = reportService;
        _excelExporter = excelExporter;
    }

    // Supports both frontend endpoint names.
    //
    // No dates = all attendance history.
    // FromDate/ToDate = custom period.
    // WeekStart = one working week.
    [HttpPost("intern-report")]
    [HttpPost("intern-progress")]
    [Authorize(Policy = "Attendance.ViewAll")]
    public async Task<IActionResult> GetInternReport(
        [FromBody] ManagerAttendanceReportRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var report =
                await _reportService.GetReportAsync(
                    request.FileNo,
                    request.WeekStart,
                    request.FromDate,
                    request.ToDate,
                    cancellationToken);

            if (report == null)
            {
                return NotFound(new
                {
                    message =
                        "No active intern matches this File Number."
                });
            }

            return Ok(report);
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new
            {
                message = exception.Message
            });
        }
    }

    // Exports the same trusted report from SQL Server.
    [HttpPost("export-excel")]
    [Authorize(Policy = "Attendance.Export")]
    public async Task<IActionResult> ExportExcel(
        [FromBody] ManagerAttendanceReportRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var report =
                await _reportService.GetReportAsync(
                    request.FileNo,
                    request.WeekStart,
                    request.FromDate,
                    request.ToDate,
                    cancellationToken);

            if (report == null)
            {
                return NotFound(new
                {
                    message =
                        "No active intern matches this File Number."
                });
            }

            var workbook =
                _excelExporter.CreateWorkbook(report);

            var periodName =
                report.IsAllHistory
                    ? "all-history"
                    : $"{report.PeriodStart:yyyy-MM-dd}-" +
                      $"to-{report.PeriodEnd:yyyy-MM-dd}";

            var fileName =
                $"attendance-{report.FileNo}-" +
                $"{periodName}.xlsx";

            return File(
                workbook,
                "application/vnd.openxmlformats-officedocument." +
                "spreadsheetml.sheet",
                fileName);
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new
            {
                message = exception.Message
            });
        }
    }
}