using InternDashBoard.Api.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace InternDashBoard.Api.Features.Email;

public sealed class EmailOutboxWorker
    : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<EmailOutboxWorker> _logger;

    public EmailOutboxWorker(
        IServiceScopeFactory scopeFactory,
        ILogger<EmailOutboxWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async System.Threading.Tasks.Task
        ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessBatchAsync(stoppingToken);

                await System.Threading.Tasks.Task.Delay(
                    TimeSpan.FromSeconds(15),
                    stoppingToken);
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                _logger.LogError(
                    exception,
                    "Email outbox processing failed.");

                await System.Threading.Tasks.Task.Delay(
                    TimeSpan.FromSeconds(30),
                    stoppingToken);
            }
        }
    }

    private async System.Threading.Tasks.Task
        ProcessBatchAsync(
            CancellationToken cancellationToken)
    {
        using var scope =
            _scopeFactory.CreateScope();

        var options = scope.ServiceProvider
            .GetRequiredService<
                IOptions<EmailOptions>>()
            .Value;

        if (!options.Enabled)
            return;

        var context = scope.ServiceProvider
            .GetRequiredService<
                InternDashBoardContext>();

        var sender = scope.ServiceProvider
            .GetRequiredService<IEmailSender>();

        var now = DateTime.UtcNow;

        var pendingEmails =
            await context.EmailOutboxes
                .Where(item =>
                    (
                        item.Status == "Pending" ||
                        item.Status == "Failed" ||
                        item.Status == "Processing"
                    ) &&
                    (
                        item.NextAttemptAt == null ||
                        item.NextAttemptAt <= now
                    ))
                .OrderBy(item => item.CreatedAt)
                .Take(20)
                .ToListAsync(cancellationToken);

        foreach (var outboxItem in pendingEmails)
        {
            // Creates a ten-minute processing lease.
            outboxItem.Status = "Processing";
            outboxItem.NextAttemptAt =
                DateTime.UtcNow.AddMinutes(10);

            await context.SaveChangesAsync(
                cancellationToken);

            try
            {
                await sender.SendAsync(
                    new EmailMessage(
                        outboxItem.ToEmail,
                        outboxItem.Subject,
                        outboxItem.HtmlBody),
                    cancellationToken);

                outboxItem.Status = "Sent";
                outboxItem.SentAt =
                    DateTime.UtcNow;

                outboxItem.NextAttemptAt = null;
                outboxItem.LastError = null;

                _logger.LogInformation(
                    "Email outbox item {EmailOutboxId} sent.",
                    outboxItem.EmailOutboxId);
            }
            catch (Exception exception)
            {
                outboxItem.Attempts++;

                outboxItem.LastError =
                    LimitError(exception.Message);

                if (outboxItem.Attempts >= 5)
                {
                    outboxItem.Status =
                        "DeadLetter";

                    outboxItem.NextAttemptAt = null;
                }
                else
                {
                    outboxItem.Status = "Failed";

                    var retryMinutes = Math.Min(
                        Math.Pow(
                            2,
                            outboxItem.Attempts),
                        60);

                    outboxItem.NextAttemptAt =
                        DateTime.UtcNow.AddMinutes(
                            retryMinutes);
                }

                _logger.LogWarning(
                    exception,
                    "Email outbox item {EmailOutboxId} failed.",
                    outboxItem.EmailOutboxId);
            }

            await context.SaveChangesAsync(
                cancellationToken);
        }
    }

    private static string LimitError(string value)
    {
        if (value.Length <= 1000)
            return value;

        return value[..1000];
    }
}