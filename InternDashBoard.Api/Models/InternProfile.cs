using System;
using System.Collections.Generic;

namespace InternDashBoard.Api.Models;

public partial class InternProfile
{
    public int UserId { get; set; }

    public string? University { get; set; }

    public string? Major { get; set; }

    public int? GraduationYear { get; set; }

    public DateOnly? InternshipStartDate { get; set; }

    public DateOnly? InternshipEndDate { get; set; }

    public int? SupervisorUserId { get; set; }

    public int? MentorUserId { get; set; }

    public string InternshipStatus { get; set; } = null!;

    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public virtual User? MentorUser { get; set; }

    public virtual User? SupervisorUser { get; set; }

    public virtual User User { get; set; } = null!;
}
