namespace InternDashBoard.Api.Models;

public class EligibleIntern
{
    public int EligibleInternId { get; set; }

    public string FileNo { get; set; } = string.Empty;

    public DateTime LastSeenAt { get; set; }

    public DateTime CreatedAt { get; set; }
}
