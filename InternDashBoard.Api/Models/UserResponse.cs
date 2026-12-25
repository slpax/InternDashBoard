namespace InternDashBoard.Api.Models;

public class UserResponse
{
    public int UserId { get; set; }

    public string? FileNo { get; set; }

    public string FullName { get; set; } = null!;

    public string Email { get; set; } = null!;

    public string? BadgeId { get; set; }

    public int? DepartmentId { get; set; }

    public bool IsActive { get; set; }
}