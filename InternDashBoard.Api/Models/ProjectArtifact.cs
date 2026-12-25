using System;
using System.Collections.Generic;

namespace InternDashBoard.Api.Models;

public partial class ProjectArtifact
{
    public int ArtifactId { get; set; }

    public int ProjectId { get; set; }

    public int UploadedByUserId { get; set; }

    public string ArtifactType { get; set; } = null!;

    public string ArtifactName { get; set; } = null!;

    public string? RepoUrl { get; set; }

    public string? DocumentUrl { get; set; }

    public string? Description { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public virtual ICollection<CodeReview> CodeReviews { get; set; } = new List<CodeReview>();

    public virtual Project Project { get; set; } = null!;

    public virtual User UploadedByUser { get; set; } = null!;
}
