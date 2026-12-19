using AnujCRM.Data;
using Microsoft.EntityFrameworkCore;

namespace AnujCRM.Services
{
    public class ActivityAutoCloseService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<ActivityAutoCloseService> _logger;

        private static readonly TimeZoneInfo IndiaTimeZone = TimeZoneInfo.FindSystemTimeZoneById("India Standard Time");

        public ActivityAutoCloseService(IServiceScopeFactory scopeFactory, ILogger<ActivityAutoCloseService> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        private static DateTime GetIndianTime()
        {
            return TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, IndiaTimeZone);
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Activity AutoClose Service Started.");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    var currentTime = GetIndianTime();

                    // Close missed previous-day activities
                    await AutoCloseActivitiesAsync(currentTime,stoppingToken);

                    // Calculate next midnight
                    var nextMidnight = currentTime.Date.AddDays(1);

                    var delay = nextMidnight - GetIndianTime();

                    _logger.LogInformation("Next AutoClose scheduled at {NextMidnight}", nextMidnight);

                    if (delay > TimeSpan.Zero)
                    {
                        await Task.Delay(delay, stoppingToken);
                    }
                }
                catch (OperationCanceledException)
                    when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex,"Activity AutoClose failed.");

                    // Retry after one minute
                    await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
                }
            }
        }

        private async Task AutoCloseActivitiesAsync(DateTime currentTime,CancellationToken cancellationToken)
        {
            using var scope = _scopeFactory.CreateScope();

            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var today = currentTime.Date;

            int affectedRows = await context.ActivityVisits
                .Where(x =>
                    x.Status == "InProgress" &&
                    x.CheckOutTime == null &&
                    x.CheckInTime != null &&
                    x.CheckInTime < today)
                .ExecuteUpdateAsync(setters => setters

                    .SetProperty(x => x.Status, "AutoClosed")

                    .SetProperty(x => x.UpdatedDate,(DateTime?)currentTime),

                    cancellationToken);

            _logger.LogInformation("AutoClose completed. Total records updated: {Count}",affectedRows);
        }
    }
}