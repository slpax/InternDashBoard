namespace InternDashBoard.Api.Models.Requests;

public class AddProjectMemberRequest
{
    public int UserId { get; set; }

    public string? ProjectRole { get; set; }
}
