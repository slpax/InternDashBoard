using System;
using System.Collections.Generic;

namespace InternDashBoard.Api.Models;

public partial class NotificationDelivery
{
    public int DeliveryId { get; set; }

    public int NotificationId { get; set; }

    public string Channel { get; set; } = null!;

    public string DeliveryStatus { get; set; } = null!;

    public DateTime? SentAt { get; set; }

    public string? ErrorMessage { get; set; }

    public int RetryCount { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual Notification Notification { get; set; } = null!;
}
