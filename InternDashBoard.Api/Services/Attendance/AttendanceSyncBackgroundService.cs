namespace InternDashBoard.Api.Services.Attendance;

public class AttendanceSyncBackgroundService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<AttendanceSyncBackgroundService> _logger;

    public AttendanceSyncBackgroundService(
        IServiceScopeFactory scopeFactory,
        ILogger<AttendanceSyncBackgroundService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        // Sync immediately when API starts
        await SyncAsync();

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                // Wait 5 minutes
                await Task.Delay(
                    TimeSpan.FromMinutes(5),
                    stoppingToken);

                await SyncAsync();
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    private async Task SyncAsync()
    {
        try
        {
            using var scope =
                _scopeFactory.CreateScope();

            var attendanceService =
                scope.ServiceProvider
                    .GetRequiredService<IAttendanceService>();

            var count =
                await attendanceService
                    .SyncFileNumbersAsync();

            _logger.LogInformation(
                "Attendance sync completed. {Count} FileNos found.",
                count);
        }
        catch (Exception ex)
        {
            // API keeps running even if external website is down
            _logger.LogError(
                ex,
                "Automatic attendance sync failed.");
        }
    }
}