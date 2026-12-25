namespace InternDashBoard.Api.Models;

public class AddProjectMemberRequest
{
    public int UserId { get; set; }

    public string? ProjectRole { get; set; }
}