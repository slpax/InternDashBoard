using HtmlAgilityPack;
using InternDashBoard.Api.Data;
using InternDashBoard.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace InternDashBoard.Api.Services.Attendance;

public sealed class HospitalAttendanceService
    : IAttendanceService
{
    private readonly HttpClient _httpClient;
    private readonly InternDashBoardContext _context;

    // Keep the remaining service code here.
    public HospitalAttendanceService(
        HttpClient httpClient,
        InternDashBoardContext context)
    {
        _httpClient = httpClient;
        _context = context;
    }

    // Reads eligible File Numbers from the attendance website.
    public async Task<int> SyncFileNumbersAsync()
    {
        using var response =
            await _httpClient.GetAsync("Attendance/Index");

        response.EnsureSuccessStatusCode();

        var html =
            await response.Content.ReadAsStringAsync();

        var document = new HtmlDocument();
        document.LoadHtml(html);

        var tableRows =
            document.DocumentNode.SelectNodes("//tr");

        if (tableRows == null)
            return 0;

        // HashSet automatically removes duplicate File Numbers.
        var fileNumbers = new HashSet<string>(
            StringComparer.OrdinalIgnoreCase);

        foreach (var tableRow in tableRows)
        {
            var cells = tableRow.SelectNodes("./td");

            if (cells == null || cells.Count == 0)
                continue;

            var fileNo = HtmlEntity
                .DeEntitize(cells[0].InnerText)
                .Trim();

            // Only accept non-empty numeric File Numbers.
            if (string.IsNullOrWhiteSpace(fileNo))
                continue;

            if (!fileNo.All(char.IsDigit))
                continue;

            fileNumbers.Add(fileNo);
        }

        var now = DateTime.UtcNow;

        // Tracking is required because LastSeenAt is updated.
        var existingInterns =
            await _context.EligibleInterns.ToListAsync();

        // GroupBy prevents a duplicate database row from
        // causing ToDictionary to throw an exception.
        var existingByFileNo = existingInterns
            .Where(intern =>
                !string.IsNullOrWhiteSpace(intern.FileNo))
            .GroupBy(
                intern => intern.FileNo,
                StringComparer.OrdinalIgnoreCase)
            .ToDictionary(
                group => group.Key,
                group => group.First(),
                StringComparer.OrdinalIgnoreCase);

        foreach (var fileNo in fileNumbers)
        {
            if (existingByFileNo.TryGetValue(
                    fileNo,
                    out var existingIntern))
            {
                // The File Number still exists on the source website.
                existingIntern.LastSeenAt = now;
            }
            else
            {
                var newIntern = new EligibleIntern
                {
                    FileNo = fileNo,
                    LastSeenAt = now,
                    CreatedAt = now
                };

                _context.EligibleInterns.Add(newIntern);
                existingByFileNo[fileNo] = newIntern;
            }
        }

        await _context.SaveChangesAsync();

        return fileNumbers.Count;
    }

    // Returns online and onsite attendance for one File Number.
    public async Task<List<AttendanceRecord>>
        GetAttendanceAsync(string fileNo)
    {
        if (string.IsNullOrWhiteSpace(fileNo))
            return new List<AttendanceRecord>();

        fileNo = fileNo.Trim();

        // The browser cannot supply UserId directly.
        // FileNo is matched to a registered database user.
        var user = await _context.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(
                existingUser =>
                    existingUser.FileNo == fileNo);

        if (user == null)
            return new List<AttendanceRecord>();

        var onsite = await _context.OnsiteAttendances
            .AsNoTracking()
            .Where(record =>
                record.UserId == user.UserId)
            .Select(record => new AttendanceRecord
            {
                FileNo = fileNo,

                Date = record.AttendanceDate
                    .ToDateTime(TimeOnly.MinValue),

                AttendanceType = "OnSite",

                CheckInTime =
                    record.CheckInTime.HasValue
                        ? record.CheckInTime.Value.TimeOfDay
                        : null,

                CheckOutTime =
                    record.CheckOutTime.HasValue
                        ? record.CheckOutTime.Value.TimeOfDay
                        : null,

                Status = record.AttendanceStatus
            })
            .ToListAsync();

        var online = await _context.OnlineAttendances
            .AsNoTracking()
            .Where(record =>
                record.UserId == user.UserId)
            .Select(record => new AttendanceRecord
            {
                FileNo = fileNo,

                Date = record.AttendanceDate
                    .ToDateTime(TimeOnly.MinValue),

                AttendanceType = "Online",

                CheckInTime =
                    record.CheckInTime.HasValue
                        ? record.CheckInTime.Value.TimeOfDay
                        : null,

                CheckOutTime =
                    record.CheckOutTime.HasValue
                        ? record.CheckOutTime.Value.TimeOfDay
                        : null,

                Status = record.AttendanceStatus
            })
            .ToListAsync();

        // Combine both sources into one newest-first list.
        return onsite
    .Concat(online)

    // WDBCS may provide Absent records for Friday
    // or Saturday. These are Saudi weekend days,
    // so they must not appear as absences.
    //
    // Real weekend attendance is preserved when
    // the intern actually checked in.
    .Where(record =>
        !IsWeekend(record.Date) ||
        !IsAbsent(record.Status))

    .OrderByDescending(record => record.Date)
    .ThenByDescending(record => record.CheckInTime)
    .ToList();
    }

    // Used during registration to confirm File Number eligibility.
    public async Task<bool> FileNoExistsAsync(
        string fileNo)
    {
        if (string.IsNullOrWhiteSpace(fileNo))
            return false;

        fileNo = fileNo.Trim();

        return await _context.EligibleInterns
            .AsNoTracking()
            .AnyAsync(intern =>
                intern.FileNo == fileNo);
    }

    // Friday and Saturday are weekend days in Saudi Arabia.
private static bool IsWeekend(DateTime date)
{
    return date.DayOfWeek == DayOfWeek.Friday ||
           date.DayOfWeek == DayOfWeek.Saturday;
}

// Supports English and Arabic absence statuses.
private static bool IsAbsent(string status)
{
    if (string.IsNullOrWhiteSpace(status))
        return false;

    return string.Equals(
               status.Trim(),
               "Absent",
               StringComparison.OrdinalIgnoreCase) ||
           string.Equals(
               status.Trim(),
               "\u063A\u0627\u0626\u0628",
               StringComparison.OrdinalIgnoreCase);
}
}