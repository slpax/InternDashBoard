using System.ComponentModel.DataAnnotations; // Gives us validation rules.

namespace InternDashBoard.Api.Models;

public class CreateUserRequest
{
    [Required] // Full name is required.
    [MaxLength(200)] // Matches the database maximum.
    public string FullName { get; set; } = null!;

    [Required] 
    [EmailAddress] 
    [MaxLength(320)] 
    public string Email { get; set; } = null!;

    [Required] 
    [MinLength(12)] 
    public string Password { get; set; } = null!;

    [MaxLength(100)] 
    public string? FileNo { get; set; }

    [MaxLength(100)] 
    public string? BadgeId { get; set; }

    public int? DepartmentId { get; set; } // Optional department.
}