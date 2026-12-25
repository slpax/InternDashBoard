using System;
using System.Collections.Generic;

namespace InternDashBoard.Api.Models;

public partial class DailyStandup
{
    public int StandupId { get; set; }

    public int UserId { get; set; }

    public DateOnly StandupDate { get; set; }

    public string? YesterdayWork { get; set; }

    public string? TodayWork { get; set; }

    public string? Blockers { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public virtual User User { get; set; } = null!;
}
