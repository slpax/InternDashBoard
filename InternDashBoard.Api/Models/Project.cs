using System;
using System.Collections.Generic;

namespace InternDashBoard.Api.Models;

public partial class Project
{
    public int ProjectId { get; set; }

    public string ProjectName { get; set; } = null!;

    public string? Description { get; set; }

    public int? DepartmentId { get; set; }

    public int? ManagerUserId { get; set; }

    public string Status { get; set; } = null!;

    public DateOnly? StartDate { get; set; }

    public DateOnly? EndDate { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public virtual Department? Department { get; set; }

    public virtual User? ManagerUser { get; set; }

    public virtual ICollection<ProjectArtifact> ProjectArtifacts { get; set; } = new List<ProjectArtifact>();

    public virtual ICollection<ProjectMember> ProjectMembers { get; set; } = new List<ProjectMember>();

    public virtual ICollection<Task> Tasks { get; set; } = new List<Task>();
}
