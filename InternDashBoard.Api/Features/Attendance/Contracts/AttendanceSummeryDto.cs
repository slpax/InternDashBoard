namespace InternDashBoard.Api.Features.Attendance.Contracts;

// Hours worked on one day, used by the weekly diagram.
public sealed record DailyHoursDto(
    DateOnly Date,
    decimal Hours
);

// Complete attendance summary used by cards and diagrams.
public sealed record AttendanceSummaryDto(
    DateOnly WeekStart,
    DateOnly WeekEnd,
    int TotalRecords,
    int Present,
    int Late,
    int Absent,
    int Excused,
    decimal TotalHoursThisWeek,
    decimal AverageHoursPerDay,
    decimal AttendancePercentage,
    IReadOnlyList<DailyHoursDto> DailyHours
);
