using System;
using System.Collections.Generic;

namespace InternDashBoard.Api.Models;

public partial class TicketAttachment
{
    public int AttachmentId { get; set; }

    public int TicketId { get; set; }

    public int UploadedByUserId { get; set; }

    public string FileName { get; set; } = null!;

    public string FileUrl { get; set; } = null!;

    public string? MimeType { get; set; }

    public long? FileSize { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual Ticket Ticket { get; set; } = null!;

    public virtual User UploadedByUser { get; set; } = null!;
}
