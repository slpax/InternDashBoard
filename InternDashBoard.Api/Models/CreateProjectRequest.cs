namespace InternDashBoard.Api.Models;

public class CreateProjectRequest
{
    public string ProjectName { get; set; } = string.Empty;

    public string? Description { get; set; }

    public int? DepartmentId { get; set; }

    public int? ManagerUserId { get; set; }

    public string Status { get; set; } = "Active";

    public DateOnly? StartDate { get; set; }

    public DateOnly? EndDate { get; set; }
}