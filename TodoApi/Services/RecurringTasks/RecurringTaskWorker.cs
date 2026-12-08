using TodoApi.Services.Todos.History;

namespace TodoApi.Services.RecurringTasks;

public sealed class RecurringTaskWorker(
    IServiceScopeFactory scopeFactory,
    TimeProvider timeProvider,
    ILogger<RecurringTaskWorker> logger) : BackgroundService
{
    private static readonly TimeSpan RetryDelay = TimeSpan.FromMinutes(5);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var today = DateOnly.FromDateTime(timeProvider.GetLocalNow().DateTime);

                await using var scope = scopeFactory.CreateAsyncScope();

                var recurringTasks = scope.ServiceProvider
                    .GetRequiredService<IRecurringTaskService>();
                var taskOutcomes = scope.ServiceProvider
                    .GetRequiredService<ITaskOutcomeService>();
                var compaction = scope.ServiceProvider
                    .GetRequiredService<ITaskOutcomeCompactionService>();

                await taskOutcomes.RecordMissedOneTimeTasksAsync(today, stoppingToken);
                await recurringTasks.ProcessDailyAsync(today, stoppingToken);
                await compaction.CompactExpiredEventsAsync(today, stoppingToken);
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogError(
                    exception,
                    "Daily task maintenance failed. Retrying in {RetryDelay}.",
                    RetryDelay);

                await Task.Delay(RetryDelay, timeProvider, stoppingToken);
                continue;
            }

            var delay = DelayUntilNextRun(timeProvider);
            await Task.Delay(delay, timeProvider, stoppingToken);
        }
    }

    private static TimeSpan DelayUntilNextRun(TimeProvider timeProvider)
    {
        var nowUtc = timeProvider.GetUtcNow();
        var timeZone = timeProvider.LocalTimeZone;
        var today = DateOnly.FromDateTime(timeProvider.GetLocalNow().DateTime);
        var nextLocalMidnight = today.AddDays(1)
            .ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified);

        // Jeśli północ nie istnieje w tej strefie z powodu zmiany czasu,
        // uruchom zadanie przy pierwszej prawidłowej lokalnej godzinie.
        while (timeZone.IsInvalidTime(nextLocalMidnight))
            nextLocalMidnight = nextLocalMidnight.AddMinutes(1);

        DateTimeOffset nextRunUtc;
        if (timeZone.IsAmbiguousTime(nextLocalMidnight))
        {
            // Większy offset oznacza wcześniejszy z dwóch momentów UTC.
            var earlierOffset = timeZone.GetAmbiguousTimeOffsets(nextLocalMidnight).Max();
            nextRunUtc = new DateTimeOffset(nextLocalMidnight, earlierOffset).ToUniversalTime();
        }
        else
        {
            var utcDateTime = TimeZoneInfo.ConvertTimeToUtc(nextLocalMidnight, timeZone);
            nextRunUtc = new DateTimeOffset(utcDateTime, TimeSpan.Zero);
        }

        return nextRunUtc - nowUtc;
    }
}
