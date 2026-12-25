using System;
using System.Collections.Generic;

namespace InternDashBoard.Api.Models;

public partial class Department
{
    public int DepartmentId { get; set; }

    public string DepartmentName { get; set; } = null!;

    public string? Description { get; set; }

    public bool IsActive { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual ICollection<Announcement> Announcements { get; set; } = new List<Announcement>();

    public virtual ICollection<Project> Projects { get; set; } = new List<Project>();

    public virtual ICollection<TelegramGroup> TelegramGroups { get; set; } = new List<TelegramGroup>();

    public virtual ICollection<User> Users { get; set; } = new List<User>();
}
