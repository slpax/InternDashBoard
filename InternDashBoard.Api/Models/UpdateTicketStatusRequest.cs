namespace InternDashBoard.Api.Models;

public class UpdateTicketStatusRequest
{
    public string Status { get; set; } = string.Empty;

    public int? AssignedToUserId { get; set; }
}
