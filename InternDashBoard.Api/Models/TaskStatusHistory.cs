using System;
using System.Collections.Generic;

namespace InternDashBoard.Api.Models;

public partial class TaskStatusHistory
{
    public int HistoryId { get; set; }

    public int TaskId { get; set; }

    public int ChangedByUserId { get; set; }

    public string? OldStatus { get; set; }

    public string NewStatus { get; set; } = null!;

    public DateTime ChangedAt { get; set; }

    public virtual User ChangedByUser { get; set; } = null!;

    public virtual Task Task { get; set; } = null!;
}
