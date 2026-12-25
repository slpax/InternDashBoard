namespace InternDashBoard.Api.Models;

public class CreateCodeReviewRequest
{
    public int InternUserId { get; set; }

    public int? ArtifactId { get; set; }

    public string FeatureName { get; set; } = string.Empty;

    public string? ReviewUrl { get; set; }
}
