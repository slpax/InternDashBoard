namespace InternDashBoard.Api.Models;

public class CreateInternRequest
{
    public int UserId { get; set; }
    public string? University { get; set; }
    public string? Major { get; set; }
    public int? GraduationYear { get; set; }
    public DateOnly? InternshipStartDate { get; set; }
    public DateOnly? InternshipEndDate { get; set; }
    public int? SupervisorUserId { get; set; }
    public int? MentorUserId { get; set; }
    public string InternshipStatus { get; set; } = "Active";
    public string? Notes { get; set; }
}