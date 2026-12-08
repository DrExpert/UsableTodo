namespace TodoApi.Services.Todos.History;

public interface ITaskOutcomeCompactionService
{
    Task CompactExpiredEventsAsync(DateOnly today, CancellationToken cancellationToken);
}
