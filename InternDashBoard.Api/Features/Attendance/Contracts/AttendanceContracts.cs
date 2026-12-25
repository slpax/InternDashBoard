using InternDashBoard.Api.Features.Attendance.Contracts;

public enum AttendanceType
{
    Online,
    OnSite
}

public enum AttendanceState
{
    Present,
    Late,
    Absent,
    Excused
}

// A validated row from Excel.
// UserId is intentionally excluded because Excel is untrusted.
public sealed record AttendanceImportRow(
    int ExcelRowNumber,
    string FileNo,
    DateOnly Date,
    AttendanceType Type,
    TimeOnly? CheckIn,
    TimeOnly? CheckOut,
    AttendanceState Status,
    string? ExternalRecordId
);

public sealed record AttendanceImportError(
    int ExcelRowNumber,
    string Message
);

public sealed record AttendanceFileParseResult(
    int TotalRows,
    IReadOnlyList<AttendanceImportRow> Rows,
    IReadOnlyList<AttendanceImportError> Errors
);

public sealed record AttendanceImportResult(
    int TotalRows,
    int InsertedRows,
    int UpdatedRows,
    int SkippedRows,
    IReadOnlyList<AttendanceImportError> Errors
);

// One bar in the weekly-hours chart.
public sealed record DailyHoursDto(
    DateOnly Date,
    decimal Hours
);

// Data required by cards and diagrams.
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