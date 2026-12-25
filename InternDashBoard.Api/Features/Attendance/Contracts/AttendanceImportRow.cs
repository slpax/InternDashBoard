using System.Security.Cryptography;
using System.Text;
using InternDashBoard.Api.Data;
using InternDashBoard.Api.Features.Attendance.Contracts;
using InternDashBoard.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace InternDashBoard.Api.Features.Attendance.Import;

public interface IAttendanceImportService
{
    Task<AttendanceImportResult> ImportAsync(
        Stream stream,
        CancellationToken cancellationToken = default);
}

public sealed class AttendanceImportService
    : IAttendanceImportService
{
    private readonly InternDashBoardContext _context;
    private readonly IAttendanceFileParser _parser;

    public AttendanceImportService(
        InternDashBoardContext context,
        IAttendanceFileParser parser)
    {
        _context = context;
        _parser = parser;
    }

    public async Task<AttendanceImportResult> ImportAsync(
        Stream stream,
        CancellationToken cancellationToken = default)
    {
        // The parser validates the Excel structure and cell values.
        var parsed = await _parser.ParseAsync(
            stream,
            cancellationToken);

        var errors = parsed.Errors.ToList();

        // Load users by FileNo.
        // UserId is never accepted from Excel.
        var fileNumbers = parsed.Rows
            .Select(row => row.FileNo)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var users = await _context.Users
            .AsNoTracking()
            .Where(user =>
                user.FileNo != null &&
                fileNumbers.Contains(user.FileNo))
            .ToListAsync(cancellationToken);

        var usersByFileNo = users
            .Where(user =>
                !string.IsNullOrWhiteSpace(user.FileNo))
            .GroupBy(
                user => user.FileNo!,
                StringComparer.OrdinalIgnoreCase)
            .ToDictionary(
                group => group.Key,
                group => group.First(),
                StringComparer.OrdinalIgnoreCase);

        // Prepare a stable ID for every Excel row.
        // Uploading the same file again updates existing records.
        var preparedRows = parsed.Rows
            .Select(row => new PreparedRow(
                row,
                CreateExternalId(row)))
            .ToList();

        var externalIds = preparedRows
            .Select(item => item.ExternalId)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var onsiteRecords = await _context
            .OnsiteAttendances
            .Where(record =>
                record.ExternalRecordId != null &&
                externalIds.Contains(record.ExternalRecordId))
            .ToListAsync(cancellationToken);

        var onlineRecords = await _context
            .OnlineAttendances
            .Where(record =>
                record.ExternalRecordId != null &&
                externalIds.Contains(record.ExternalRecordId))
            .ToListAsync(cancellationToken);

        var onsiteById = onsiteRecords
            .GroupBy(record => record.ExternalRecordId!)
            .ToDictionary(
                group => group.Key,
                group => group.First(),
                StringComparer.OrdinalIgnoreCase);

        var onlineById = onlineRecords
            .GroupBy(record => record.ExternalRecordId!)
            .ToDictionary(
                group => group.Key,
                group => group.First(),
                StringComparer.OrdinalIgnoreCase);

        var inserted = 0;
        var updated = 0;
        var now = DateTime.UtcNow;

        foreach (var prepared in preparedRows)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var row = prepared.Row;

            if (!usersByFileNo.TryGetValue(
                    row.FileNo,
                    out var user))
            {
                errors.Add(new AttendanceImportError(
                    row.ExcelRowNumber,
                    "No registered user matches this FileNo."));

                continue;
            }

            if (row.Type == AttendanceType.OnSite)
            {
                if (onsiteById.TryGetValue(
                        prepared.ExternalId,
                        out var existing))
                {
                    UpdateOnsite(existing, row, now);
                    updated++;
                }
                else
                {
                    var created = CreateOnsite(
                        user.UserId,
                        prepared.ExternalId,
                        row,
                        now);

                    _context.OnsiteAttendances.Add(created);
                    onsiteById[prepared.ExternalId] = created;
                    inserted++;
                }
            }
            else
            {
                if (onlineById.TryGetValue(
                        prepared.ExternalId,
                        out var existing))
                {
                    UpdateOnline(existing, row, now);
                    updated++;
                }
                else
                {
                    var created = CreateOnline(
                        user.UserId,
                        prepared.ExternalId,
                        row,
                        now);

                    _context.OnlineAttendances.Add(created);
                    onlineById[prepared.ExternalId] = created;
                    inserted++;
                }
            }
        }

        // A single SaveChanges call is committed atomically.
        if (inserted > 0 || updated > 0)
        {
            await _context.SaveChangesAsync(
                cancellationToken);
        }

        var skipped = Math.Max(
            0,
            parsed.TotalRows - inserted - updated);

        return new AttendanceImportResult(
            parsed.TotalRows,
            inserted,
            updated,
            skipped,
            errors);
    }

    private static string CreateExternalId(
        AttendanceImportRow row)
    {
        if (!string.IsNullOrWhiteSpace(
                row.ExternalRecordId))
        {
            return row.ExternalRecordId.Trim();
        }

        var source = string.Join(
            "|",
            row.FileNo,
            row.Date.ToString("yyyy-MM-dd"),
            row.Type,
            row.CheckIn?.ToString("HH:mm") ?? "",
            row.CheckOut?.ToString("HH:mm") ?? "");

        var hash = SHA256.HashData(
            Encoding.UTF8.GetBytes(source));

        // A deterministic ID prevents duplicate imports.
        return $"XL-{Convert.ToHexString(hash)[..32]}";
    }

    private static DateTime? ConvertTime(
        DateOnly date,
        TimeOnly? time)
    {
        return time.HasValue
            ? date.ToDateTime(time.Value)
            : null;
    }

    private static OnsiteAttendance CreateOnsite(
        int userId,
        string externalId,
        AttendanceImportRow row,
        DateTime now)
    {
        return new OnsiteAttendance
        {
            UserId = userId,
            ExternalRecordId = externalId,
            AttendanceDate = row.Date,
            CheckInTime = ConvertTime(
                row.Date,
                row.CheckIn),
            CheckOutTime = ConvertTime(
                row.Date,
                row.CheckOut),
            AttendanceStatus = row.Status.ToString(),
            SourceSystem = "ExcelImport",
            SyncedAt = now,
            CreatedAt = now
        };
    }

    private static void UpdateOnsite(
        OnsiteAttendance record,
        AttendanceImportRow row,
        DateTime now)
    {
        record.AttendanceDate = row.Date;
        record.CheckInTime = ConvertTime(
            row.Date,
            row.CheckIn);
        record.CheckOutTime = ConvertTime(
            row.Date,
            row.CheckOut);
        record.AttendanceStatus =
            row.Status.ToString();
        record.SourceSystem = "ExcelImport";
        record.SyncedAt = now;
    }

    private static OnlineAttendance CreateOnline(
        int userId,
        string externalId,
        AttendanceImportRow row,
        DateTime now)
    {
        return new OnlineAttendance
        {
            UserId = userId,
            ExternalRecordId = externalId,
            AttendanceDate = row.Date,
            CheckInTime = ConvertTime(
                row.Date,
                row.CheckIn),
            CheckOutTime = ConvertTime(
                row.Date,
                row.CheckOut),
            AttendanceStatus = row.Status.ToString(),
            SourceSystem = "ExcelImport",
            SyncedAt = now,
            CreatedAt = now
        };
    }

    private static void UpdateOnline(
        OnlineAttendance record,
        AttendanceImportRow row,
        DateTime now)
    {
        record.AttendanceDate = row.Date;
        record.CheckInTime = ConvertTime(
            row.Date,
            row.CheckIn);
        record.CheckOutTime = ConvertTime(
            row.Date,
            row.CheckOut);
        record.AttendanceStatus =
            row.Status.ToString();
        record.SourceSystem = "ExcelImport";
        record.SyncedAt = now;
    }

    private sealed record PreparedRow(
        AttendanceImportRow Row,
        string ExternalId);
}