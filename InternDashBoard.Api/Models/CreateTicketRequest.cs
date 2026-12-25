namespace InternDashBoard.Api.Models;

public class CreateTicketRequest
{
    public int? CategoryId { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public string Priority { get; set; } = "Medium";
}
