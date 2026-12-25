namespace InternDashBoard.Api.Models;

public sealed class AccountSecurityToken
{
    public long TokenId { get; set; }

    public int UserId { get; set; }

    // PasswordReset or EmailChange.
    public string Purpose { get; set; } = null!;

    // Only the SHA-256 token hash is stored.
    public string TokenHash { get; set; } = null!;

    public string? PendingEmail { get; set; }

    public DateTime ExpiresAt { get; set; }

    public DateTime? UsedAt { get; set; }

    public DateTime CreatedAt { get; set; }
}