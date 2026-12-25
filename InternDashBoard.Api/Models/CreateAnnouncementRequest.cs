namespace InternDashBoard.Api.Models;

public class CreateAnnouncementRequest
{
    public string Title { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public int? DepartmentId { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public bool PublishNow { get; set; }
}
