using System;
using System.Collections.Generic;

namespace InternDashBoard.Api.Models;

public partial class CodeReview
{
    public int ReviewId { get; set; }

    public int InternUserId { get; set; }

    public int ReviewerUserId { get; set; }

    public int? ArtifactId { get; set; }

    public string FeatureName { get; set; } = null!;

    public string? ReviewUrl { get; set; }

    public string? Feedback { get; set; }

    public decimal? Rating { get; set; }

    public string Status { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    public DateTime? ReviewedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public virtual ProjectArtifact? Artifact { get; set; }

    public virtual User InternUser { get; set; } = null!;

    public virtual User ReviewerUser { get; set; } = null!;
}
