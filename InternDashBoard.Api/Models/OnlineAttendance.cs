using System;
using System.Collections.Generic;

namespace InternDashBoard.Api.Models;

public partial class OnlineAttendance
{
    public int OnlineAttendanceId { get; set; }

    public int UserId { get; set; }

    public string? ExternalRecordId { get; set; }

    public DateOnly AttendanceDate { get; set; }

    public DateTime? CheckInTime { get; set; }

    public DateTime? CheckOutTime { get; set; }

    public string AttendanceStatus { get; set; } = null!;

    public string SourceSystem { get; set; } = null!;

    public DateTime SyncedAt { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual User User { get; set; } = null!;
}
