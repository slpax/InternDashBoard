using System;
using System.Collections.Generic;

namespace InternDashBoard.Api.Models;

public partial class AccessRequest
{
    public int RequestId { get; set; }

    public int UserId { get; set; }

    public string SystemName { get; set; } = null!;

    public string AccessLevel { get; set; } = null!;

    public string? Reason { get; set; }

    public string Status { get; set; } = null!;

    public int? ReviewedByUserId { get; set; }

    public DateTime RequestedAt { get; set; }

    public DateTime? ReviewedAt { get; set; }

    public DateTime? ExpiresAt { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public virtual User? ReviewedByUser { get; set; }

    public virtual User User { get; set; } = null!;
}
