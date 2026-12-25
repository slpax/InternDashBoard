using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using HtmlAgilityPack;

namespace InternDashBoard.Api.Features.Attendance.Sync;

// Downloads and parses the external WDBCS attendance page.
// This class does not write anything to SQL Server.
public sealed class WdbcsAttendanceWebsiteClient
    : IAttendanceWebsiteClient
{
    private readonly HttpClient _httpClient;

    public WdbcsAttendanceWebsiteClient(
        HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<IReadOnlyList<AttendanceWebsiteEvent>>
        GetEventsAsync(
            CancellationToken cancellationToken = default)
    {
        // Download only the response headers first.
        // The body is read after its reported size is checked.
        using var response = await _httpClient.GetAsync(
            "Attendance/Index",
            HttpCompletionOption.ResponseHeadersRead,
            cancellationToken);

        // Throws an exception for responses such as
        // 404, 500 or 503.
        response.EnsureSuccessStatusCode();

        // WDBCS returns one large HTML table.
        // This limit protects our API from an unexpectedly
        // massive response while allowing the normal page.
        const long maximumBytes =
            64L * 1024L * 1024L;

        // Check the size reported in the HTTP headers.
        if (response.Content.Headers.ContentLength
                is long declaredBytes &&
            declaredBytes > maximumBytes)
        {
            throw new InvalidDataException(
                "The attendance website response is too large. " +
                $"Reported size: " +
                $"{declaredBytes / 1024d / 1024d:F2} MB.");
        }

        // Read the HTML after the header check succeeds.
        var html = await response.Content
            .ReadAsStringAsync(cancellationToken);

        // A string length counts characters, not bytes.
        // Checking UTF-8 bytes gives a more accurate size.
        var actualBytes =
            Encoding.UTF8.GetByteCount(html);

        if (actualBytes > maximumBytes)
        {
            throw new InvalidDataException(
                "The attendance website response is too large. " +
                $"Actual size: " +
                $"{actualBytes / 1024d / 1024d:F2} MB.");
        }

        // Load the downloaded HTML into HtmlAgilityPack.
        var document = new HtmlDocument();
        document.LoadHtml(html);

        // Select table rows that contain table cells.
        var tableRows = document.DocumentNode
            .SelectNodes("//table//tr[td]");

        if (tableRows == null)
        {
            return Array.Empty<AttendanceWebsiteEvent>();
        }

        var events =
            new List<AttendanceWebsiteEvent>();

        foreach (var tableRow in tableRows)
        {
            var cells =
                tableRow.SelectNodes("./td");

            // Expected columns:
            // File Number, Date, Time and Status.
            if (cells == null || cells.Count < 4)
                continue;

            var fileNo =
                Clean(cells[0].InnerText);

            var dateText =
                Clean(cells[1].InnerText);

            var timeText =
                Clean(cells[2].InnerText);

            var status =
                Clean(cells[3].InnerText);

            // Only accept numeric File Numbers.
            if (string.IsNullOrWhiteSpace(fileNo) ||
                !fileNo.All(char.IsDigit))
            {
                continue;
            }

            if (!TryParseDate(
                    dateText,
                    out var attendanceDate))
            {
                continue;
            }

            if (!TryParseTime(
                    timeText,
                    out var attendanceTime))
            {
                continue;
            }

            events.Add(
                new AttendanceWebsiteEvent(
                    fileNo,
                    attendanceDate,
                    attendanceTime,
                    status));
        }

        return events;
    }

    // Decodes HTML text and removes extra whitespace.
    private static string Clean(string value)
    {
        var decoded =
            HtmlEntity.DeEntitize(value);

        return Regex.Replace(
                decoded,
                @"\s+",
                " ")
            .Trim();
    }

    // Converts the WDBCS date into DateOnly.
    private static bool TryParseDate(
        string value,
        out DateOnly result)
    {
        var formats = new[]
        {
            "M/d/yyyy",
            "MM/dd/yyyy"
        };

        return DateOnly.TryParseExact(
            value,
            formats,
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out result);
    }

    // Converts the WDBCS time into TimeOnly.
    private static bool TryParseTime(
        string value,
        out TimeOnly result)
    {
        var formats = new[]
        {
            "h:mm tt",
            "hh:mm tt"
        };

        return TimeOnly.TryParseExact(
            value,
            formats,
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out result);
    }
}