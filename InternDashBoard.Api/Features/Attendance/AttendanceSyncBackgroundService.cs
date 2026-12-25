namespace InternDashBoard.Api.Features.Attendance.Sync;

// One raw event from the external attendance website.
public sealed record AttendanceWebsiteEvent(
    string FileNo,
    DateOnly Date,
    TimeOnly Time,
    string RawStatus);

// Result of synchronizing the website into SQL Server.
public sealed record AttendanceWebsiteSyncResult(
    int SourceEvents,
    int RegisteredInternEvents,
    int DailyRecords,
    int InsertedRows,
    int UpdatedRows,
    int IgnoredUnregisteredRows,
    DateTime SyncedAt);

public interface IAttendanceWebsiteClient
{
    Task<IReadOnlyList<AttendanceWebsiteEvent>>
        GetEventsAsync(
            CancellationToken cancellationToken = default);
}

public interface IAttendanceWebsiteSyncService
{
    Task<AttendanceWebsiteSyncResult>
        SyncRegisteredInternsAsync(
            CancellationToken cancellationToken = default);
}