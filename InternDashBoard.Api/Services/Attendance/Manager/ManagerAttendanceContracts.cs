namespace InternDashBoard.Api.Features.Attendance.Manager;

// The Manager identifies an intern only by FileNo.
// UserId is never accepted from the browser.
public sealed record ManagerAttendanceReportRequest(
    string FileNo,
    DateOnly? WeekStart = null,
    DateOnly? FromDate = null,
    DateOnly? ToDate = null
);

// One working day's attendance.
public sealed record ManagerAttendanceDayDto(
    DateOnly Date,
    string DayName,
    string AttendanceType,
    DateTime? CheckInTime,
    DateTime? CheckOutTime,
    string Status,
    decimal Hours
);

// One week's diagram data.
public sealed record ManagerAttendanceWeekDto(
    DateOnly WeekStart,
    decimal TotalHours,
    int Present,
    int Late,
    int Absent
);

// Complete attendance report.
public sealed record ManagerAttendanceReportDto(
    string FileNo,
    string FullName,

    // Kept for compatibility with the Excel exporter.
    DateOnly WeekStart,
    DateOnly WeekEnd,

    int Present,
    int Late,
    int Absent,
    int Excused,
    decimal TotalHours,
    decimal AverageHoursPerWorkedDay,
    decimal AttendancePercentage,
    IReadOnlyList<ManagerAttendanceDayDto> Days
)
{
    // Clearer names for the frontend.
    public DateOnly PeriodStart => WeekStart;
    public DateOnly PeriodEnd => WeekEnd;

    public bool IsAllHistory { get; init; }

    public decimal AverageHoursPerWeek { get; init; }

    public IReadOnlyList<ManagerAttendanceWeekDto>
        WeeklyProgress { get; init; } =
            Array.Empty<ManagerAttendanceWeekDto>();
}