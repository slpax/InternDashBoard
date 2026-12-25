using System.ComponentModel.DataAnnotations; // Gives us validation rules.

namespace InternDashBoard.Api.Models;

public class UpdateUserRequest
{
    [Required] // Full name cannot be empty.
    [MaxLength(200)] // Matches the database maximum.
    public string FullName { get; set; } = null!;

    [Required] // Email cannot be empty.
    [EmailAddress] // Checks the email format.
    [MaxLength(320)] // Matches the database maximum.
    public string Email { get; set; } = null!;

    [MaxLength(100)] // Limits the file number.
    public string? FileNo { get; set; }

    [MaxLength(100)] // Limits the badge ID.
    public string? BadgeId { get; set; }

    public int? DepartmentId { get; set; } // Department can be changed.
}