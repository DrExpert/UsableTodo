using TodoApi.DTOs;
using TodoApi.Models.Todos;
using TodoApi.Models.Todos.History;

namespace TodoApi.Services.Todos.History;

public interface ITaskOutcomeService
{
    Task RecordCompletionAsync(
        Todo todo,
        DateOnly completedOn,
        DateTimeOffset completedAtUtc,
        CancellationToken cancellationToken = default);

    Task RecordMissedAsync(
        Todo todo,
        DateOnly dueDate,
        DateTimeOffset recordedAtUtc,
        CancellationToken cancellationToken = default);

    Task RecordSkippedAsync(
        Todo templateTodo,
        Guid taskDefinitionKey,
        Guid taskInstanceKey,
        int recurringSeriesId,
        DateOnly scheduledDate,
        TaskOutcomeEventType type,
        DateTimeOffset recordedAtUtc,
        CancellationToken cancellationToken = default);

    Task RecordMissedOneTimeTasksAsync(DateOnly today, CancellationToken cancellationToken);

    Task<List<TaskOutcomeHistoryDTO>?> GetTaskHistoryAsync(
        int todoId,
        int userId,
        CancellationToken cancellationToken);

    Task RecordCancelledAsync(
        Todo todo,
        DateOnly cancelledOn,
        DateTimeOffset cancelledAtUtc,
        CancellationToken cancellationToken = default);
}
