namespace InternDashBoard.Api.Features.Email;

public sealed record EmailMessage(
    string ToEmail,
    string Subject,
    string HtmlBody);

public interface IEmailSender
{
    System.Threading.Tasks.Task SendAsync(
        EmailMessage message,
        CancellationToken cancellationToken = default);
}