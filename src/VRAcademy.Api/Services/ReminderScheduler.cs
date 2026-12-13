namespace VRAcademy.Api.Services;

public sealed class ReminderScheduler(IServiceScopeFactory scopes, ILogger<ReminderScheduler> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            var now = DateTimeOffset.UtcNow;
            var scheduled = new DateTimeOffset(now.UtcDateTime.Date.AddHours(8));
            if (now.Hour == 8)
            {
                try
                {
                    await using var scope = scopes.CreateAsyncScope();
                    await scope.ServiceProvider.GetRequiredService<AutomaticReminders>().RunAsync(now, stoppingToken);
                }
                catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
                {
                    logger.LogError("Automatic reminder job failed: {Reason}", ex.GetType().Name);
                    await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken);
                    continue;
                }
            }
            if (scheduled <= now) scheduled = scheduled.AddDays(1);
            var delay = scheduled - DateTimeOffset.UtcNow;
            if (delay > TimeSpan.Zero) await Task.Delay(delay, stoppingToken);
        }
    }
}
