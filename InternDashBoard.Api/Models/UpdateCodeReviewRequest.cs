namespace InternDashBoard.Api.Models;

public class UpdateCodeReviewRequest
{
    public string? Feedback { get; set; }

    public decimal? Rating { get; set; }

    public string Status { get; set; } = string.Empty;
}
