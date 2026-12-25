using ClosedXML.Excel;

namespace InternDashBoard.Api.Features.Attendance.Manager;

public interface IManagerAttendanceExcelExporter
{
    byte[] CreateWorkbook(
        ManagerAttendanceReportDto report);
}

// Creates a readable Excel workbook.
//
// The workbook contains summary cards, colored diagrams
// and a detailed attendance table.
public sealed class ManagerAttendanceExcelExporter
    : IManagerAttendanceExcelExporter
{
    public byte[] CreateWorkbook(
        ManagerAttendanceReportDto report)
    {
        using var workbook = new XLWorkbook();

        CreateSummarySheet(workbook, report);
        CreateDetailsSheet(workbook, report);

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);

        return stream.ToArray();
    }

    private static void CreateSummarySheet(
        XLWorkbook workbook,
        ManagerAttendanceReportDto report)
    {
        var sheet =
            workbook.Worksheets.Add("Weekly Summary");

        sheet.Range("A1:M1").Merge();

        sheet.Cell("A1").Value =
            "Intern Attendance Weekly Report";

        sheet.Cell("A1").Style.Font.Bold = true;
        sheet.Cell("A1").Style.Font.FontSize = 18;
        sheet.Cell("A1").Style.Alignment.Horizontal =
            XLAlignmentHorizontalValues.Center;

        sheet.Cell("A3").Value = "Intern Name";
        sheet.Cell("B3").Value = report.FullName;

        sheet.Cell("A4").Value = "File Number";
        sheet.Cell("B4").Value = report.FileNo;

        sheet.Cell("A5").Value = "Week";
        sheet.Cell("B5").Value =
            $"{report.WeekStart:yyyy-MM-dd} to " +
            $"{report.WeekEnd:yyyy-MM-dd}";

        WriteSummaryValue(
            sheet,
            7,
            "Present",
            report.Present,
            XLColor.LightGreen);

        WriteSummaryValue(
            sheet,
            8,
            "Late",
            report.Late,
            XLColor.Orange);

        WriteSummaryValue(
            sheet,
            9,
            "Absent",
            report.Absent,
            XLColor.LightCoral);

        WriteSummaryValue(
            sheet,
            10,
            "Excused",
            report.Excused,
            XLColor.LightBlue);

        sheet.Cell("A12").Value = "Total Hours";
        sheet.Cell("B12").Value = report.TotalHours;

        sheet.Cell("A13").Value =
            "Average Hours / Worked Day";

        sheet.Cell("B13").Value =
            report.AverageHoursPerWorkedDay;

        sheet.Cell("A14").Value =
            "Attendance Percentage";

        sheet.Cell("B14").Value =
            report.AttendancePercentage / 100m;

        sheet.Cell("B14")
            .Style.NumberFormat.Format = "0.00%";

        // Daily-hours diagram.
        sheet.Cell("A17").Value = "Daily Hours Diagram";
        sheet.Cell("A17").Style.Font.Bold = true;

        sheet.Cell("A18").Value = "Date";
        sheet.Cell("B18").Value = "Day";
        sheet.Cell("C18").Value = "Hours";

        for (var barColumn = 4;
             barColumn <= 13;
             barColumn++)
        {
            sheet.Cell(18, barColumn).Value =
                $"{barColumn - 3}h";
        }

        var row = 19;

        foreach (var day in report.Days)
        {
            sheet.Cell(row, 1).Value =
                day.Date.ToDateTime(TimeOnly.MinValue);

            sheet.Cell(row, 1)
                .Style.NumberFormat.Format =
                    "yyyy-MM-dd";

            sheet.Cell(row, 2).Value =
                day.DayName;

            sheet.Cell(row, 3).Value =
                day.Hours;

            // Each blue cell represents approximately
            // one completed hour.
            var completedHours = Math.Clamp(
                (int)Math.Ceiling(day.Hours),
                0,
                10);

            for (var hour = 1;
                 hour <= 10;
                 hour++)
            {
                var cell =
                    sheet.Cell(row, hour + 3);

                if (hour <= completedHours)
                {
                    cell.Style.Fill.BackgroundColor =
                        XLColor.CornflowerBlue;
                }
                else
                {
                    cell.Style.Fill.BackgroundColor =
                        XLColor.WhiteSmoke;
                }

                cell.Style.Border.OutsideBorder =
                    XLBorderStyleValues.Thin;
            }

            row++;
        }

        sheet.Range("A3:A14")
            .Style.Font.Bold = true;

        sheet.Range("A18:M18")
            .Style.Font.Bold = true;

        sheet.Range("A18:M18")
            .Style.Fill.BackgroundColor =
                XLColor.LightGray;

        sheet.Columns().AdjustToContents();

        // Prevent diagram columns from becoming too wide.
        for (var column = 4;
             column <= 13;
             column++)
        {
            sheet.Column(column).Width = 5;
        }

        sheet.SheetView.FreezeRows(1);
    }

    private static void WriteSummaryValue(
        IXLWorksheet sheet,
        int row,
        string label,
        int value,
        XLColor color)
    {
        sheet.Cell(row, 1).Value = label;
        sheet.Cell(row, 2).Value = value;

        sheet.Cell(row, 1).Style.Font.Bold = true;

        sheet.Cell(row, 2)
            .Style.Fill.BackgroundColor = color;

        // Five colored cells represent the five
        // Sunday–Thursday workdays.
        for (var day = 1; day <= 5; day++)
        {
            var diagramCell =
                sheet.Cell(row, day + 3);

            diagramCell.Style.Border.OutsideBorder =
                XLBorderStyleValues.Thin;

            diagramCell.Style.Fill.BackgroundColor =
                day <= value
                    ? color
                    : XLColor.WhiteSmoke;
        }
    }

    private static void CreateDetailsSheet(
        XLWorkbook workbook,
        ManagerAttendanceReportDto report)
    {
        var sheet =
            workbook.Worksheets.Add("Attendance Details");

        var headers = new[]
        {
            "Date",
            "Day",
            "Type",
            "Check In",
            "Check Out",
            "Status",
            "Hours"
        };

        for (var index = 0;
             index < headers.Length;
             index++)
        {
            sheet.Cell(1, index + 1).Value =
                headers[index];
        }

        sheet.Range(1, 1, 1, headers.Length)
            .Style.Font.Bold = true;

        sheet.Range(1, 1, 1, headers.Length)
            .Style.Fill.BackgroundColor =
                XLColor.LightGray;

        var row = 2;

        foreach (var day in report.Days)
        {
            sheet.Cell(row, 1).Value =
                day.Date.ToDateTime(TimeOnly.MinValue);

            sheet.Cell(row, 1)
                .Style.NumberFormat.Format =
                    "yyyy-MM-dd";

            sheet.Cell(row, 2).Value =
                day.DayName;

            sheet.Cell(row, 3).Value =
                day.AttendanceType;

            sheet.Cell(row, 4).Value =
                day.CheckInTime?.ToString("HH:mm")
                ?? "-";

            sheet.Cell(row, 5).Value =
                day.CheckOutTime?.ToString("HH:mm")
                ?? "-";

            sheet.Cell(row, 6).Value =
                day.Status;

            sheet.Cell(row, 7).Value =
                day.Hours;

            ApplyStatusColor(
                sheet.Cell(row, 6),
                day.Status);

            row++;
        }

        if (report.Days.Count > 0)
        {
            var table = sheet
                .Range(
                    1,
                    1,
                    row - 1,
                    headers.Length)
                .CreateTable("AttendanceDetails");

            table.Theme =
                XLTableTheme.TableStyleMedium2;
        }

        sheet.Columns().AdjustToContents();
        sheet.SheetView.FreezeRows(1);
    }

    private static void ApplyStatusColor(
        IXLCell cell,
        string status)
    {
        cell.Style.Fill.BackgroundColor =
            status switch
            {
                "Present" => XLColor.LightGreen,
                "Late" => XLColor.Orange,
                "Absent" => XLColor.LightCoral,
                "Excused" => XLColor.LightBlue,
                _ => XLColor.LightGray
            };
    }
}