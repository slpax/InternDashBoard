using System.Globalization;
using ClosedXML.Excel;
using InternDashBoard.Api.Features.Attendance.Contracts;

namespace InternDashBoard.Api.Features.Attendance.Import;

public interface IAttendanceFileParser
{
    Task<AttendanceFileParseResult> ParseAsync(
        Stream stream,
        CancellationToken cancellationToken = default);
}

// This class only understands Excel.
// It does not know anything about EF Core or SQL Server.
public sealed class AttendanceExcelFileParser
    : IAttendanceFileParser
{
    private const int MaximumRows = 1500;

    public Task<AttendanceFileParseResult> ParseAsync(
        Stream stream,
        CancellationToken cancellationToken = default)
    {
        using var workbook = new XLWorkbook(stream);

        var worksheet = workbook.Worksheets.FirstOrDefault()
            ?? throw new InvalidDataException(
                "The workbook does not contain a worksheet.");

        var lastRow = worksheet.LastRowUsed()?.RowNumber() ?? 0;
        var lastColumn =
            worksheet.LastColumnUsed()?.ColumnNumber() ?? 0;

        if (lastRow < 2 || lastColumn == 0)
        {
            throw new InvalidDataException(
                "The worksheet does not contain attendance rows.");
        }

        // Read and normalize headings from row 1.
        var headings = new Dictionary<string, int>(
            StringComparer.OrdinalIgnoreCase);

        for (var column = 1; column <= lastColumn; column++)
        {
            var heading = NormalizeHeading(
                worksheet.Cell(1, column).GetString());

            if (!string.IsNullOrWhiteSpace(heading))
                headings.TryAdd(heading, column);
        }

        var fileNoColumn = FindRequiredColumn(
            headings,
            "FileNo",
            "FileNumber",
            "رقمالملف");

        var dateColumn = FindRequiredColumn(
            headings,
            "Date",
            "AttendanceDate",
            "التاريخ");

        var typeColumn = FindRequiredColumn(
            headings,
            "Type",
            "AttendanceType",
            "النوع",
            "نوعالحضور");

        var checkInColumn = FindRequiredColumn(
            headings,
            "CheckIn",
            "CheckInTime",
            "وقتالدخول",
            "الدخول");

        var checkOutColumn = FindRequiredColumn(
            headings,
            "CheckOut",
            "CheckOutTime",
            "وقتالخروج",
            "الخروج");

        var statusColumn = FindRequiredColumn(
            headings,
            "Status",
            "AttendanceStatus",
            "الحالة",
            "حالةالحضور");

        var externalIdColumn = FindOptionalColumn(
            headings,
            "ExternalRecordId",
            "RecordId",
            "معرفالسجل");

        var records = new List<AttendanceImportRow>();
        var errors = new List<AttendanceImportError>();
        var totalRows = 0;

        for (var rowNumber = 2;
             rowNumber <= lastRow;
             rowNumber++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var fileNo = worksheet
                .Cell(rowNumber, fileNoColumn)
                .GetFormattedString(CultureInfo.InvariantCulture)
                .Trim();

            // Ignore completely empty lines.
            if (string.IsNullOrWhiteSpace(fileNo))
                continue;

            totalRows++;

            if (totalRows > MaximumRows)
            {
                throw new InvalidDataException(
                    $"The file cannot contain more than {MaximumRows} rows.");
            }

            if (!fileNo.All(char.IsDigit))
            {
                errors.Add(new AttendanceImportError(
                    rowNumber,
                    "FileNo must contain digits only."));
                continue;
            }

            if (!TryReadDate(
                    worksheet.Cell(rowNumber, dateColumn),
                    out var date))
            {
                errors.Add(new AttendanceImportError(
                    rowNumber,
                    "Date is invalid. Use yyyy-MM-dd."));
                continue;
            }

            var typeText = worksheet
                .Cell(rowNumber, typeColumn)
                .GetString();

            if (!TryReadType(typeText, out var type))
            {
                errors.Add(new AttendanceImportError(
                    rowNumber,
                    "Type must be Online or OnSite."));
                continue;
            }

            var statusText = worksheet
                .Cell(rowNumber, statusColumn)
                .GetString();

            if (!TryReadStatus(statusText, out var status))
            {
                errors.Add(new AttendanceImportError(
                    rowNumber,
                    "Status must be Present, Late, Absent or Excused."));
                continue;
            }

            if (!TryReadTime(
                    worksheet.Cell(rowNumber, checkInColumn),
                    out var checkIn))
            {
                errors.Add(new AttendanceImportError(
                    rowNumber,
                    "CheckIn time is invalid."));
                continue;
            }

            if (!TryReadTime(
                    worksheet.Cell(rowNumber, checkOutColumn),
                    out var checkOut))
            {
                errors.Add(new AttendanceImportError(
                    rowNumber,
                    "CheckOut time is invalid."));
                continue;
            }

            if (checkIn.HasValue &&
                checkOut.HasValue &&
                checkOut.Value <= checkIn.Value)
            {
                errors.Add(new AttendanceImportError(
                    rowNumber,
                    "CheckOut must be later than CheckIn."));
                continue;
            }

            var externalId = externalIdColumn.HasValue
                ? worksheet
                    .Cell(rowNumber, externalIdColumn.Value)
                    .GetString()
                    .Trim()
                : null;

            records.Add(new AttendanceImportRow(
                rowNumber,
                fileNo,
                date,
                type,
                checkIn,
                checkOut,
                status,
                string.IsNullOrWhiteSpace(externalId)
                    ? null
                    : externalId));
        }

        return Task.FromResult(
            new AttendanceFileParseResult(
                totalRows,
                records,
                errors));
    }

    private static string NormalizeHeading(string value)
    {
        return value
            .Trim()
            .Replace(" ", "")
            .Replace("_", "")
            .Replace("-", "");
    }

    private static int FindRequiredColumn(
        IReadOnlyDictionary<string, int> headings,
        params string[] aliases)
    {
        var column = FindOptionalColumn(headings, aliases);

        if (!column.HasValue)
        {
            throw new InvalidDataException(
                $"Required Excel heading is missing: {aliases[0]}.");
        }

        return column.Value;
    }

    private static int? FindOptionalColumn(
        IReadOnlyDictionary<string, int> headings,
        params string[] aliases)
    {
        foreach (var alias in aliases)
        {
            if (headings.TryGetValue(
                    NormalizeHeading(alias),
                    out var column))
            {
                return column;
            }
        }

        return null;
    }

    private static bool TryReadDate(
        IXLCell cell,
        out DateOnly date)
    {
        if (cell.TryGetValue<DateTime>(out var dateTime))
        {
            date = DateOnly.FromDateTime(dateTime);
            return true;
        }

        var text = cell.GetString().Trim();

        return DateOnly.TryParseExact(
            text,
            ["yyyy-MM-dd", "dd/MM/yyyy", "MM/dd/yyyy"],
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out date);
    }

    private static bool TryReadTime(
        IXLCell cell,
        out TimeOnly? time)
    {
        if (cell.IsEmpty())
        {
            time = null;
            return true;
        }

        if (cell.TryGetValue<TimeSpan>(out var timeSpan))
        {
            time = TimeOnly.FromTimeSpan(timeSpan);
            return true;
        }

        if (cell.TryGetValue<DateTime>(out var dateTime))
        {
            time = TimeOnly.FromDateTime(dateTime);
            return true;
        }

        var text = cell.GetString().Trim();

        if (TimeOnly.TryParseExact(
                text,
                ["HH:mm", "H:mm", "hh:mm tt", "h:mm tt"],
                CultureInfo.InvariantCulture,
                DateTimeStyles.AllowWhiteSpaces,
                out var parsed))
        {
            time = parsed;
            return true;
        }

        time = null;
        return false;
    }

    private static bool TryReadType(
        string value,
        out AttendanceType type)
    {
        var normalized = NormalizeHeading(value).ToLowerInvariant();

        switch (normalized)
        {
            case "online":
            case "remote":
            case " عنبعد":
            case "عن بعد":
            case "الكتروني":
            case "إلكتروني":
                type = AttendanceType.Online;
                return true;

            case "onsite":
            case "on-site":
            case "حضوري":
            case "ميداني":
                type = AttendanceType.OnSite;
                return true;

            default:
                type = default;
                return false;
        }
    }

    private static bool TryReadStatus(
        string value,
        out AttendanceState status)
    {
        var normalized = NormalizeHeading(value).ToLowerInvariant();

        switch (normalized)
        {
            case "present":
            case "حاضر":
                status = AttendanceState.Present;
                return true;

            case "late":
            case "متأخر":
                status = AttendanceState.Late;
                return true;

            case "absent":
            case "غائب":
                status = AttendanceState.Absent;
                return true;

            case "excused":
            case "عذرمقبول":
            case "بعذر":
                status = AttendanceState.Excused;
                return true;

            default:
                status = default;
                return false;
        }
    }
}