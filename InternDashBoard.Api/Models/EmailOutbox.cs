namespace InternDashBoard.Api.Models;

public sealed class EmailOutbox
{
    public long EmailOutboxId { get; set; }

    public int? RecipientUserId { get; set; }

    public string ToEmail { get; set; } = null!;

    public string Subject { get; set; } = null!;

    public string HtmlBody { get; set; } = null!;

    public string EventType { get; set; } = null!;

    public int? EntityId { get; set; }

    // Prevents duplicate emails.
    public string DeduplicationKey { get; set; } = null!;

    // Pending, Processing, Failed, Sent or DeadLetter.
    public string Status { get; set; } = "Pending";

    public int Attempts { get; set; }

    public DateTime? NextAttemptAt { get; set; }

    public DateTime? SentAt { get; set; }

    public string? LastError { get; set; }

    public DateTime CreatedAt { get; set; }
}