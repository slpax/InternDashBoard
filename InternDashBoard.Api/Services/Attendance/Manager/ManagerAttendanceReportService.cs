using System.Globalization;
using InternDashBoard.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace InternDashBoard.Api.Features.Attendance.Manager;

public interface IManagerAttendanceReportService
{
    Task<ManagerAttendanceReportDto?> GetReportAsync(
        string fileNo,
        DateOnly? requestedWeekStart,
        DateOnly? fromDate = null,
        DateOnly? toDate = null,
        CancellationToken cancellationToken = default);
}

// Calculates attendance reports.
//
// It does not handle HTTP and does not create Excel files.
public sealed class ManagerAttendanceReportService
    : IManagerAttendanceReportService
{
    private readonly InternDashBoardContext _context;

    public ManagerAttendanceReportService(
        InternDashBoardContext context)
    {
        _context = context;
    }

    public async Task<ManagerAttendanceReportDto?>
        GetReportAsync(
            string fileNo,
            DateOnly? requestedWeekStart,
            DateOnly? fromDate = null,
            DateOnly? toDate = null,
            CancellationToken cancellationToken = default)
    {
        fileNo = NormalizeFileNo(fileNo);

        ValidateDates(fromDate, toDate);

        // Find an active intern using FileNo.
        // UserId stays inside the backend.
        var intern = await _context.Users
            .AsNoTracking()
            .Where(user =>
                user.IsActive &&
                user.FileNo == fileNo &&
                user.UserRoles.Any(userRole =>
                    userRole.Role.RoleName == "Intern"))
            .Select(user => new
            {
                user.UserId,
                user.FileNo,
                user.FullName
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (intern == null ||
            string.IsNullOrWhiteSpace(intern.FileNo))
        {
            return null;
        }

        var todayInRiyadh = DateOnly.FromDateTime(
            DateTime.UtcNow.AddHours(3));

        DateOnly? rangeStart = null;
        DateOnly? rangeEnd = null;

        var hasCustomPeriod =
            fromDate.HasValue || toDate.HasValue;

        var isAllHistory =
            !hasCustomPeriod &&
            !requestedWeekStart.HasValue;

        // Custom period has priority.
        if (hasCustomPeriod)
        {
            rangeStart = fromDate;
            rangeEnd = toDate;
        }
        // WeekStart remains supported for old clients.
        else if (requestedWeekStart.HasValue)
        {
            rangeStart = NormalizeToSunday(
                requestedWeekStart.Value);

            // Saudi working week: Sunday through Thursday.
            rangeEnd = rangeStart.Value.AddDays(4);
        }

        var onsiteQuery = _context.OnsiteAttendances
            .AsNoTracking()
            .Where(record =>
                record.UserId == intern.UserId);

        var onlineQuery = _context.OnlineAttendances
            .AsNoTracking()
            .Where(record =>
                record.UserId == intern.UserId);

        if (rangeStart.HasValue)
        {
            var start = rangeStart.Value;

            onsiteQuery = onsiteQuery.Where(record =>
                record.AttendanceDate >= start);

            onlineQuery = onlineQuery.Where(record =>
                record.AttendanceDate >= start);
        }

        if (rangeEnd.HasValue)
        {
            var end = rangeEnd.Value;

            onsiteQuery = onsiteQuery.Where(record =>
                record.AttendanceDate <= end);

            onlineQuery = onlineQuery.Where(record =>
                record.AttendanceDate <= end);
        }

        var onsite = await onsiteQuery
            .Select(record => new WorkEntry(
                record.AttendanceDate,
                record.CheckInTime,
                record.CheckOutTime,
                record.AttendanceStatus,
                "OnSite"))
            .ToListAsync(cancellationToken);

        var online = await onlineQuery
            .Select(record => new WorkEntry(
                record.AttendanceDate,
                record.CheckInTime,
                record.CheckOutTime,
                record.AttendanceStatus,
                "Online"))
            .ToListAsync(cancellationToken);

        // Combine both attendance sources.
        //
        // Friday and Saturday are excluded even if an
        // incorrect old absence record exists.
        var days = onsite
            .Concat(online)
            .Where(entry =>
                IsSaudiWorkingDay(entry.Date))
            .GroupBy(entry => entry.Date)
            .OrderBy(group => group.Key)
            .Select(CreateDailyResult)
            .ToList();

        var present = days.Count(day =>
            day.Status == "Present");

        var late = days.Count(day =>
            day.Status == "Late");

        var absent = days.Count(day =>
            day.Status == "Absent");

        var excused = days.Count(day =>
            day.Status == "Excused");

        var totalHours = Math.Round(
            days.Sum(day => day.Hours),
            2);

        var workedDays = days.Count(day =>
            day.Hours > 0);

        var averageHoursPerWorkedDay =
            workedDays == 0
                ? 0
                : Math.Round(
                    totalHours / workedDays,
                    2);

        var countedDays =
            present + late + absent + excused;

        var attendancePercentage =
            countedDays == 0
                ? 0
                : Math.Round(
                    (present + late) * 100m /
                    countedDays,
                    2);

        var weeklyProgress = days
            .GroupBy(day =>
                NormalizeToSunday(day.Date))
            .OrderBy(group =>
                group.Key)
            .Select(group =>
                new ManagerAttendanceWeekDto(
                    group.Key,

                    Math.Round(
                        group.Sum(day => day.Hours),
                        2),

                    group.Count(day =>
                        day.Status == "Present"),

                    group.Count(day =>
                        day.Status == "Late"),

                    group.Count(day =>
                        day.Status == "Absent")))
            .ToList();

        var averageHoursPerWeek =
            weeklyProgress.Count == 0
                ? 0
                : Math.Round(
                    weeklyProgress.Average(
                        week => week.TotalHours),
                    2);

        // For a filtered report, display the requested
        // period even if no attendance exists.
        //
        // For all history, use the earliest and latest
        // actual attendance dates.
        var periodStart =
            rangeStart ??
            (days.Count > 0
                ? days.Min(day => day.Date)
                : todayInRiyadh);

        var periodEnd =
            rangeEnd ??
            (days.Count > 0
                ? days.Max(day => day.Date)
                : todayInRiyadh);

        return new ManagerAttendanceReportDto(
            intern.FileNo,
            intern.FullName,
            periodStart,
            periodEnd,
            present,
            late,
            absent,
            excused,
            totalHours,
            averageHoursPerWorkedDay,
            attendancePercentage,
            days)
        {
            IsAllHistory = isAllHistory,
            AverageHoursPerWeek =
                averageHoursPerWeek,
            WeeklyProgress =
                weeklyProgress
        };
    }

    private static ManagerAttendanceDayDto
        CreateDailyResult(
            IGrouping<DateOnly, WorkEntry> group)
    {
        var entries = group.ToList();

        var checkIns = entries
            .Where(entry =>
                entry.CheckInTime.HasValue)
            .Select(entry =>
                entry.CheckInTime!.Value)
            .ToList();

        var checkOuts = entries
            .Where(entry =>
                entry.CheckOutTime.HasValue)
            .Select(entry =>
                entry.CheckOutTime!.Value)
            .ToList();

        var firstCheckIn =
            checkIns.Count == 0
                ? (DateTime?)null
                : checkIns.Min();

        var lastCheckOut =
            checkOuts.Count == 0
                ? (DateTime?)null
                : checkOuts.Max();

        var hours = entries
            .Where(entry =>
                entry.CheckInTime.HasValue &&
                entry.CheckOutTime.HasValue &&
                entry.CheckOutTime.Value >
                    entry.CheckInTime.Value)
            .Sum(entry =>
                Convert.ToDecimal(
                    (entry.CheckOutTime!.Value -
                     entry.CheckInTime!.Value)
                    .TotalHours));

        var attendanceType = string.Join(
            " + ",
            entries
                .Select(entry =>
                    entry.AttendanceType)
                .Distinct(
                    StringComparer.OrdinalIgnoreCase));

        var status =
            ResolveDailyStatus(entries);

        var dayName = group.Key
            .ToDateTime(TimeOnly.MinValue)
            .ToString(
                "dddd",
                CultureInfo.InvariantCulture);

        return new ManagerAttendanceDayDto(
            group.Key,
            dayName,
            attendanceType,
            firstCheckIn,
            lastCheckOut,
            status,
            Math.Round(hours, 2));
    }

    private static string ResolveDailyStatus(
        IReadOnlyCollection<WorkEntry> entries)
    {
        // Late has priority over Present.
        if (entries.Any(entry =>
                IsStatus(
                    entry.Status,
                    "Late",
                    "متأخر",
                    "متاخر")))
        {
            return "Late";
        }

        if (entries.Any(entry =>
                IsStatus(
                    entry.Status,
                    "Present",
                    "حاضر")))
        {
            return "Present";
        }

        if (entries.Any(entry =>
                IsStatus(
                    entry.Status,
                    "Excused",
                    "بعذر",
                    "عذر مقبول")))
        {
            return "Excused";
        }

        if (entries.Any(entry =>
                IsStatus(
                    entry.Status,
                    "Absent",
                    "غائب")))
        {
            return "Absent";
        }

        // A real check-in proves attendance even when
        // the external status is unfamiliar.
        if (entries.Any(entry =>
                entry.CheckInTime.HasValue))
        {
            return "Present";
        }

        return "Unknown";
    }

    private static bool IsSaudiWorkingDay(
        DateOnly date)
    {
        return date.DayOfWeek != DayOfWeek.Friday &&
               date.DayOfWeek != DayOfWeek.Saturday;
    }

    private static DateOnly NormalizeToSunday(
        DateOnly date)
    {
        return date.AddDays(
            -(int)date.DayOfWeek);
    }

    private static bool IsStatus(
        string? value,
        params string[] expectedStatuses)
    {
        if (string.IsNullOrWhiteSpace(value))
            return false;

        return expectedStatuses.Any(expected =>
            string.Equals(
                value.Trim(),
                expected,
                StringComparison.OrdinalIgnoreCase));
    }

    private static void ValidateDates(
        DateOnly? fromDate,
        DateOnly? toDate)
    {
        if (fromDate.HasValue &&
            toDate.HasValue &&
            fromDate.Value > toDate.Value)
        {
            throw new ArgumentException(
                "From Date cannot be after To Date.");
        }
    }

    private static string NormalizeFileNo(
        string fileNo)
    {
        if (string.IsNullOrWhiteSpace(fileNo))
        {
            throw new ArgumentException(
                "File Number is required.");
        }

        fileNo = fileNo.Trim();

        if (!fileNo.All(char.IsDigit))
        {
            throw new ArgumentException(
                "File Number must contain numbers only.");
        }

        if (fileNo.Length > 20)
        {
            throw new ArgumentException(
                "File Number is too long.");
        }

        return fileNo;
    }

    private sealed record WorkEntry(
        DateOnly Date,
        DateTime? CheckInTime,
        DateTime? CheckOutTime,
        string Status,
        string AttendanceType
    );
}