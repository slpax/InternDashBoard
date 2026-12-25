using System;
using System.Collections.Generic;

namespace InternDashBoard.Api.Models;

public partial class Announcement
{
    public int AnnouncementId { get; set; }

    public string Title { get; set; } = null!;

    public string Body { get; set; } = null!;

    public int CreatedByUserId { get; set; }

    public int? DepartmentId { get; set; }

    public bool IsPublished { get; set; }

    public DateTime? PublishedAt { get; set; }

    public DateTime? ExpiresAt { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public virtual User CreatedByUser { get; set; } = null!;

    public virtual Department? Department { get; set; }
}
