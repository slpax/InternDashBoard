using System;
using System.Collections.Generic;

namespace InternDashBoard.Api.Models;

public partial class Task
{
    public int TaskId { get; set; }

    public string Title { get; set; } = null!;

    public string? Description { get; set; }

    public int CreatedByUserId { get; set; }

    public int AssignedToUserId { get; set; }

    public int? ProjectId { get; set; }

    public string? TechStack { get; set; }

    public string Status { get; set; } = null!;

    public string Priority { get; set; } = null!;

    public DateOnly? StartDate { get; set; }

    public DateOnly? DueDate { get; set; }

    public DateTime? CompletedAt { get; set; }

    public bool IsArchived { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public virtual User AssignedToUser { get; set; } = null!;

    public virtual User CreatedByUser { get; set; } = null!;

    public virtual Project? Project { get; set; }

    public virtual ICollection<TaskComment> TaskComments { get; set; } = new List<TaskComment>();

    public virtual ICollection<TaskStatusHistory> TaskStatusHistories { get; set; } = new List<TaskStatusHistory>();
}
