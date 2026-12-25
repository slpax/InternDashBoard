using System.ComponentModel.DataAnnotations;

namespace InternDashBoard.Api.Models;

public class LoginRequest
{
    // Login with e-mail (staff/admins) or with File Number (interns).
    [EmailAddress]
    public string? Email { get; set; }

    public string? FileNo { get; set; }

    [Required]
    public string Password { get; set; } = null!;
}
