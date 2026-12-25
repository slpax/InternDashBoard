using System;
using System.Collections.Generic;

namespace InternDashBoard.Api.Models;

public partial class TelegramGroup
{
    public int TelegramGroupId { get; set; }

    public int? DepartmentId { get; set; }

    public string GroupName { get; set; } = null!;

    public string ChatId { get; set; } = null!;

    public bool IsActive { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual Department? Department { get; set; }
}
