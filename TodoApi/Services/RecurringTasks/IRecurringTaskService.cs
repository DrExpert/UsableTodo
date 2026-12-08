namespace TodoApi.Services.RecurringTasks;

public interface IRecurringTaskService
{
    Task OnTodoCompletedAsync(int todoid, DateOnly completedOn);
    Task ProcessDailyAsync(DateOnly today, CancellationToken cancellationToken);

}
