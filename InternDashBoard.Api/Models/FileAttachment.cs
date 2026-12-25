using System;
using System.Collections.Generic;

namespace InternDashBoard.Api.Models;

public partial class FileAttachment
{
    public int AttachmentId { get; set; }

    public int UploadedByUserId { get; set; }

    public string FileName { get; set; } = null!;

    public string StorageKey { get; set; } = null!;

    public string? MimeType { get; set; }

    public long? FileSize { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual User UploadedByUser { get; set; } = null!;
}
