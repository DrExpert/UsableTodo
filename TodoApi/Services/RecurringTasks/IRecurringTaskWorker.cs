namespace TodoApi.Services.RecurringTasks;

public interface IRecurringTaskWorker
{
    Task ExecuteAsync(CancellationToken stoppingToken);
}
