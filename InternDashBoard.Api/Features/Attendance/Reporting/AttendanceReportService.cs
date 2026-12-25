using InternDashBoard.Api.Data;
using InternDashBoard.Api.Features.Attendance.Contracts;
using Microsoft.EntityFrameworkCore;

namespace InternDashBoard.Api.Features.Attendance.Reporting;

public interface IAttendanceReportService
{
    Task<AttendanceSummaryDto> GetWeeklySummaryAsync(
        int userId,
        DateOnly? requestedWeekStart,
        CancellationToken cancellationToken = default);
}

// This service only calculates reports.
// It does not parse Excel or handle HTTP.
public sealed class AttendanceReportService
    : IAttendanceReportService
{
    private readonly InternDashBoardContext _context;

    public AttendanceReportService(
        InternDashBoardContext context)
    {
        _context = context;
    }

    public async Task<AttendanceSummaryDto>
        GetWeeklySummaryAsync(
            int userId,
            DateOnly? requestedWeekStart,
            CancellationToken cancellationToken = default)
    {
        var todayInRiyadh = DateOnly.FromDateTime(
            DateTime.UtcNow.AddHours(3));

        // Sunday is day zero in DayOfWeek.
        var weekStart = requestedWeekStart
            ?? todayInRiyadh.AddDays(
                -(int)todayInRiyadh.DayOfWeek);

        var weekEnd = weekStart.AddDays(4);

        var onsite = await _context.OnsiteAttendances
            .AsNoTracking()
            .Where(record =>
                record.UserId == userId &&
                record.AttendanceDate >= weekStart &&
                record.AttendanceDate <= weekEnd)
            .Select(record => new WorkEntry(
                record.AttendanceDate,
                record.CheckInTime,
                record.CheckOutTime,
                record.AttendanceStatus))
            .ToListAsync(cancellationToken);

        var online = await _context.OnlineAttendances
            .AsNoTracking()
            .Where(record =>
                record.UserId == userId &&
                record.AttendanceDate >= weekStart &&
                record.AttendanceDate <= weekEnd)
            .Select(record => new WorkEntry(
                record.AttendanceDate,
                record.CheckInTime,
                record.CheckOutTime,
                record.AttendanceStatus))
            .ToListAsync(cancellationToken);

        var entries = onsite
            .Concat(online)
            .ToList();

        var present = entries.Count(entry =>
            IsStatus(entry.Status, "Present", "حاضر"));

        var late = entries.Count(entry =>
            IsStatus(entry.Status, "Late", "متأخر"));

        var absent = entries.Count(entry =>
            IsStatus(entry.Status, "Absent", "غائب"));

        var excused = entries.Count(entry =>
            IsStatus(
                entry.Status,
                "Excused",
                "بعذر",
                "عذر مقبول"));

        var hoursByDate = entries
            .Where(entry =>
                entry.CheckIn.HasValue &&
                entry.CheckOut.HasValue &&
                entry.CheckOut.Value > entry.CheckIn.Value)
            .GroupBy(entry => entry.Date)
            .ToDictionary(
                group => group.Key,
                group => group.Sum(entry =>
                    Convert.ToDecimal(
                        (entry.CheckOut!.Value -
                         entry.CheckIn!.Value).TotalHours)));

        var dailyHours = Enumerable
            .Range(0, 5)
            .Select(offset =>
            {
                var date = weekStart.AddDays(offset);
                var hours = hoursByDate.GetValueOrDefault(date);

                return new DailyHoursDto(
                    date,
                    Math.Round(hours, 2));
            })
            .ToList();

        var totalHours = Math.Round(
            dailyHours.Sum(day => day.Hours),
            2);

        var workedDays = dailyHours.Count(day =>
            day.Hours > 0);

        var averageHours = workedDays == 0
            ? 0
            : Math.Round(totalHours / workedDays, 2);

        var attendancePercentage = entries.Count == 0
            ? 0
            : Math.Round(
                (present + late) * 100m / entries.Count,
                2);

        return new AttendanceSummaryDto(
            weekStart,
            weekEnd,
            entries.Count,
            present,
            late,
            absent,
            excused,
            totalHours,
            averageHours,
            attendancePercentage,
            dailyHours);
    }

    private static bool IsStatus(
        string value,
        params string[] expected)
    {
        return expected.Any(status =>
            string.Equals(
                value.Trim(),
                status,
                StringComparison.OrdinalIgnoreCase));
    }

    private sealed record WorkEntry(
        DateOnly Date,
        DateTime? CheckIn,
        DateTime? CheckOut,
        string Status
    );
}