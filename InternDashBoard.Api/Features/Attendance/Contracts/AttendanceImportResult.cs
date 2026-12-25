namespace InternDashBoard.Api.Features.Attendance.Contracts;

// Describes one Excel row that could not be imported.
public sealed record AttendanceImportError(
    int ExcelRowNumber,
    string Message
);

// Returned to the manager after importing an Excel file.
public sealed record AttendanceImportResult(
    int TotalRows,
    int InsertedRows,
    int UpdatedRows,
    int SkippedRows,
    IReadOnlyList<AttendanceImportError> Errors
);