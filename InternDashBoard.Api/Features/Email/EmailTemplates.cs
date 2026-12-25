using System.Net;

namespace InternDashBoard.Api.Features.Email;

public sealed record EmailContent(
    string Subject,
    string HtmlBody);

public static class EmailTemplates
{
    public static EmailContent TaskAssigned(
        string fullName,
        string taskTitle,
        string? description,
        string? dueDate,
        string dashboardUrl)
    {
        var safeName = Encode(fullName);
        var safeTitle = Encode(taskTitle);
        var safeDescription = Encode(
            description ?? "لا يوجد وصف إضافي.");

        var safeDueDate = Encode(
            dueDate ?? "غير محدد");

        var safeUrl = Encode(dashboardUrl);

        var subject =
            $"مهمة جديدة: {taskTitle}";

        var body = $"""
            <!doctype html>
            <html lang="ar" dir="rtl">
            <body style="margin:0;background:#f4f0e8;font-family:Arial,sans-serif;color:#173d32">
              <div style="max-width:620px;margin:30px auto;background:#fffdf8;border:1px solid #e5dac6;border-radius:18px;overflow:hidden">
                <div style="padding:24px;background:#173d32;color:#fff">
                  <h1 style="margin:0;font-size:22px">بوابة التدريب الداخلي</h1>
                  <p style="margin:8px 0 0;color:#e8d8b7">مدينة الملك فهد الطبية</p>
                </div>

                <div style="padding:28px">
                  <p>مرحبًا {safeName}،</p>

                  <h2 style="color:#173d32">
                    تم إسناد مهمة جديدة إليك
                  </h2>

                  <p><strong>المهمة:</strong> {safeTitle}</p>
                  <p><strong>الوصف:</strong> {safeDescription}</p>
                  <p><strong>تاريخ الاستحقاق:</strong> {safeDueDate}</p>

                  <a href="{safeUrl}"
                     style="display:inline-block;margin-top:18px;padding:12px 22px;border-radius:10px;background:#24624f;color:#fff;text-decoration:none">
                    فتح بوابة التدريب
                  </a>

                  <p style="margin-top:28px;color:#756d61;font-size:12px">
                    سجّل الدخول إلى البوابة لعرض التفاصيل وتحديث حالة المهمة.
                  </p>
                </div>
              </div>
            </body>
            </html>
            """;

        return new EmailContent(subject, body);
    }

    public static EmailContent AnnouncementPublished(
        string fullName,
        string announcementTitle,
        string announcementBody,
        DateTime? expiresAt,
        string dashboardUrl)
    {
        var safeName = Encode(fullName);
        var safeTitle = Encode(announcementTitle);
        var safeBody = Encode(announcementBody);
        var safeUrl = Encode(dashboardUrl);

        var expiryText = expiresAt.HasValue
            ? Encode(expiresAt.Value.ToString(
                "yyyy-MM-dd"))
            : "غير محدد";

        var subject =
            $"إعلان جديد: {announcementTitle}";

        var body = $"""
            <!doctype html>
            <html lang="ar" dir="rtl">
            <body style="margin:0;background:#f4f0e8;font-family:Arial,sans-serif;color:#173d32">
              <div style="max-width:620px;margin:30px auto;background:#fffdf8;border:1px solid #e5dac6;border-radius:18px;overflow:hidden">
                <div style="padding:24px;background:#173d32;color:#fff">
                  <h1 style="margin:0;font-size:22px">إعلان برنامج التدريب</h1>
                  <p style="margin:8px 0 0;color:#e8d8b7">مدينة الملك فهد الطبية</p>
                </div>

                <div style="padding:28px">
                  <p>مرحبًا {safeName}،</p>

                  <h2>{safeTitle}</h2>

                  <p style="line-height:1.8">
                    {safeBody}
                  </p>

                  <p>
                    <strong>تاريخ انتهاء الإعلان:</strong>
                    {expiryText}
                  </p>

                  <a href="{safeUrl}"
                     style="display:inline-block;margin-top:18px;padding:12px 22px;border-radius:10px;background:#24624f;color:#fff;text-decoration:none">
                    فتح بوابة التدريب
                  </a>
                </div>
              </div>
            </body>
            </html>
            """;

        return new EmailContent(subject, body);
    }

    private static string Encode(string value)
    {
        return WebUtility.HtmlEncode(value);
    }
}