namespace InternDashBoard.Api.Models.Requests;

public class CreateTaskRequest
{
    public string Title { get; set; } = string.Empty;

    public string? Description { get; set; }

    public int AssignedToUserId { get; set; }

    public int? ProjectId { get; set; }

    public string? TechStack { get; set; }

    public string Priority { get; set; } = "Medium";

    public DateOnly? StartDate { get; set; }

    public DateOnly? DueDate { get; set; }
}
