using System.Net;
using System.Text.RegularExpressions;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;

namespace InternDashBoard.Api.Features.Email;

public sealed class SmtpEmailSender : IEmailSender
{
    private readonly EmailOptions _options;

    public SmtpEmailSender(
        IOptions<EmailOptions> options)
    {
        _options = options.Value;
    }

    public async System.Threading.Tasks.Task SendAsync(
        EmailMessage message,
        CancellationToken cancellationToken = default)
    {
        ValidateConfiguration();

        var email = new MimeMessage();

        email.From.Add(new MailboxAddress(
            _options.FromName,
            _options.FromAddress));

        email.To.Add(
            MailboxAddress.Parse(message.ToEmail));

        email.Subject = message.Subject;

        email.Body = new BodyBuilder
        {
            HtmlBody = message.HtmlBody,

            // Provides a basic plain-text alternative.
            TextBody = ConvertHtmlToText(
                message.HtmlBody)
        }.ToMessageBody();

        using var client = new SmtpClient();

        var security = GetSecurityOption(
            _options.Smtp.Security);

        await client.ConnectAsync(
            _options.Smtp.Host,
            _options.Smtp.Port,
            security,
            cancellationToken);

        if (!string.IsNullOrWhiteSpace(
                _options.Smtp.Username))
        {
            await client.AuthenticateAsync(
                _options.Smtp.Username,
                _options.Smtp.Password,
                cancellationToken);
        }

        await client.SendAsync(
            email,
            cancellationToken);

        await client.DisconnectAsync(
            true,
            cancellationToken);
    }

    private void ValidateConfiguration()
    {
        if (!_options.Enabled)
        {
            throw new InvalidOperationException(
                "Email sending is disabled.");
        }

        if (string.IsNullOrWhiteSpace(
                _options.FromAddress))
        {
            throw new InvalidOperationException(
                "Email FromAddress is missing.");
        }

        if (string.IsNullOrWhiteSpace(
                _options.Smtp.Host))
        {
            throw new InvalidOperationException(
                "SMTP Host is missing.");
        }

        if (_options.Smtp.Port <= 0)
        {
            throw new InvalidOperationException(
                "SMTP Port is invalid.");
        }
    }

    private static SecureSocketOptions
        GetSecurityOption(string value)
    {
        return value.Trim().ToLowerInvariant() switch
        {
            "sslonconnect" =>
                SecureSocketOptions.SslOnConnect,

            "starttlswhenavailable" =>
                SecureSocketOptions
                    .StartTlsWhenAvailable,

            "none" =>
                SecureSocketOptions.None,

            _ =>
                SecureSocketOptions.StartTls
        };
    }

    private static string ConvertHtmlToText(
        string html)
    {
        var withoutTags = Regex.Replace(
            html,
            "<[^>]+>",
            " ");

        var decoded =
            WebUtility.HtmlDecode(withoutTags);

        return Regex.Replace(
                decoded,
                @"\s+",
                " ")
            .Trim();
    }
}