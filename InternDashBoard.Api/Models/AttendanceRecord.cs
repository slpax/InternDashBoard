namespace InternDashBoard.Api.Models;

public class AttendanceRecord
{
    public string FileNo { get; set; } = string.Empty;

    public DateTime Date { get; set; }

    public string AttendanceType { get; set; }
        = string.Empty;

    public TimeSpan? CheckInTime { get; set; }

    // Required for daily and weekly hour calculations.
    public TimeSpan? CheckOutTime { get; set; }

    public string Status { get; set; }
        = string.Empty;
}