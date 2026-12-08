using Microsoft.EntityFrameworkCore;
using TodoApi.Data;
using TodoApi.DTOs;
using TodoApi.Services.RecurringTasks;
using TodoApi.Models.TodoGroups;
using TodoApi.Models.Todos;
using TodoApi.Models.Todos.History;
using TodoApi.Models.Todos.Recurrence;

namespace TodoApi.Services.Todos.History;

public sealed class TaskOutcomeService(
    TodoDb db,
    TimeProvider timeProvider) : ITaskOutcomeService
{
    public async Task RecordCompletionAsync(
        Todo todo,
        DateOnly completedOn,
        DateTimeOffset completedAtUtc,
        CancellationToken cancellationToken = default)
    {
        var existingCompletion = await db.TaskOutcomeEvents.AnyAsync(
            e => e.TaskInstanceKey == todo.TaskInstanceKey &&
                (e.Type == TaskOutcomeEventType.Completed ||
                 e.Type == TaskOutcomeEventType.CompletedOnTime ||
                 e.Type == TaskOutcomeEventType.CompletedLate),
            cancellationToken);

        if (existingCompletion)
            return;

        var missedDueDate = await db.TaskOutcomeEvents
            .Where(e => e.TaskInstanceKey == todo.TaskInstanceKey &&
                e.Type == TaskOutcomeEventType.Missed)
            .Select(e => e.DueDateSnapshot)
            .FirstOrDefaultAsync(cancellationToken);

        var deadline = missedDueDate ?? GetEffectiveDeadline(todo);

        var eventType = deadline is null
            ? TaskOutcomeEventType.Completed
            : completedOn > deadline.Value
                ? TaskOutcomeEventType.CompletedLate
                : TaskOutcomeEventType.CompletedOnTime;

        db.TaskOutcomeEvents.Add(CreateEvent(
            todo,
            eventType,
            completedOn,
            deadline,
            completedAtUtc,
            deadline is DateOnly dueDate && completedOn > dueDate
                ? completedOn.DayNumber - dueDate.DayNumber
                : null));
    }

    public Task RecordMissedAsync(
        Todo todo,
        DateOnly dueDate,
        DateTimeOffset recordedAtUtc,
        CancellationToken cancellationToken = default)
    {
        var missedOn = dueDate.AddDays(1);
        db.TaskOutcomeEvents.Add(CreateEvent(
            todo,
            TaskOutcomeEventType.Missed,
            missedOn,
            dueDate,
            recordedAtUtc,
            null));

        return Task.CompletedTask;
    }

    public Task RecordSkippedAsync(
        Todo templateTodo,
        Guid taskDefinitionKey,
        Guid taskInstanceKey,
        int recurringSeriesId,
        DateOnly scheduledDate,
        TaskOutcomeEventType type,
        DateTimeOffset recordedAtUtc,
        CancellationToken cancellationToken = default)
    {
        db.TaskOutcomeEvents.Add(new TaskOutcomeEvent
        {
            TaskDefinitionKey = taskDefinitionKey,
            TaskInstanceKey = taskInstanceKey,
            UserId = templateTodo.UserId,
            RecurringSeriesIdSnapshot = recurringSeriesId,
            TaskNameSnapshot = templateTodo.Name,
            TaskDescriptionSnapshot = templateTodo.Description,
            TodoGroupIdSnapshot = templateTodo.TodoGroupId,
            TodoGroupNameSnapshot = templateTodo.TodoGroup?.Name,
            Type = type,
            EventDate = scheduledDate,
            DueDateSnapshot = scheduledDate,
            RecordedAtUtc = recordedAtUtc,
            CompletedSubtasksCount = 0,
            SubtasksCount = 0
        });

        return Task.CompletedTask;
    }

    public async Task RecordMissedOneTimeTasksAsync(DateOnly today, CancellationToken cancellationToken)
    {
        var overdueTodos = await db.Todos
            .Where(todo =>
                todo.ArchivedAtUtc == null &&
                !todo.IsComplete &&
                todo.DueDate < today &&
                todo.RecurrenceOccurrence == null &&
                !db.TaskOutcomeEvents.Any(e =>
                    e.TaskInstanceKey == todo.TaskInstanceKey &&
                    e.Type == TaskOutcomeEventType.Missed))
            .Include(todo => todo.TodoGroup)
            .Include(todo => todo.Subtasks)
            .ToListAsync(cancellationToken);

        var recordedAtUtc = timeProvider.GetUtcNow();
        foreach (var todo in overdueTodos)
            await RecordMissedAsync(todo, todo.DueDate!.Value, recordedAtUtc, cancellationToken);

        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<List<TaskOutcomeHistoryDTO>?> GetTaskHistoryAsync(
        int todoId,
        int userId,
        CancellationToken cancellationToken)
    {
        var task = await db.AccessibleTodos(userId)
            .Where(todo => todo.Id == todoId)
            .Select(todo => new { todo.TaskDefinitionKey, todo.Name })
            .FirstOrDefaultAsync(cancellationToken);

        if (task is null)
            return null;

        return await db.TaskOutcomeEvents
            .Where(e => e.TaskDefinitionKey == task.TaskDefinitionKey)
            .OrderBy(e => e.EventDate)
            .ThenBy(e => e.RecordedAtUtc)
            .Select(e => new TaskOutcomeHistoryDTO(
                e.TaskInstanceKey,
                e.TaskNameSnapshot == string.Empty ? task.Name : e.TaskNameSnapshot,
                e.Type,
                e.EventDate,
                e.DueDateSnapshot,
                e.RecordedAtUtc,
                e.CompletedAtUtc,
                e.DaysLate))
            .ToListAsync(cancellationToken);
    }

    public Task RecordCancelledAsync(
        Todo todo,
        DateOnly cancelledOn,
        DateTimeOffset cancelledAtUtc,
        CancellationToken cancellationToken = default)
    {
        var deadline = GetEffectiveDeadline(todo);

        db.TaskOutcomeEvents.Add(CreateEvent(
            todo,
            TaskOutcomeEventType.Cancelled,
            cancelledOn,
            deadline,
            cancelledAtUtc,
            daysLate: null));

        return Task.CompletedTask;
    }

    private static TaskOutcomeEvent CreateEvent(
        Todo todo,
        TaskOutcomeEventType type,
        DateOnly eventDate,
        DateOnly? dueDateSnapshot,
        DateTimeOffset recordedAtUtc,
        int? daysLate) =>
        new()
        {
            TaskDefinitionKey = todo.TaskDefinitionKey,
            TaskInstanceKey = todo.TaskInstanceKey,
            UserId = todo.UserId,
            TodoIdSnapshot = todo.Id,
            RecurringSeriesIdSnapshot = todo.RecurrenceOccurrence?.RecurringSeriesId,
            TaskNameSnapshot = todo.Name,
            TaskDescriptionSnapshot = todo.Description,
            TodoGroupIdSnapshot = todo.TodoGroupId,
            TodoGroupNameSnapshot = todo.TodoGroup?.Name,
            Type = type,
            EventDate = eventDate,
            DueDateSnapshot = dueDateSnapshot,
            RecordedAtUtc = recordedAtUtc,
            CompletedAtUtc = type is TaskOutcomeEventType.Completed or
                TaskOutcomeEventType.CompletedOnTime or TaskOutcomeEventType.CompletedLate
                    ? recordedAtUtc
                    : null,
            DaysLate = daysLate,
            CompletedSubtasksCount = todo.Subtasks.Count(subtask => subtask.IsCompleted),
            SubtasksCount = todo.Subtasks.Count
        };

    private static DateOnly? GetEffectiveDeadline(Todo todo)
    {
        if (todo.RecurrenceOccurrence is not { } occurrence)
            return todo.DueDate;

        var series = occurrence.RecurringSeries;
        if (!RecurrenceDeadlinePolicy.TryGetDeadline(
            occurrence.ScheduledDate,
            todo.DueDate,
            series.RecurrenceType,
            series.RecurrenceInterval,
            series.RecurrenceDayOfMonth,
            out var recurrenceDeadline))
        {
            throw new InvalidOperationException(
                $"Invalid deadline configuration for task occurrence {occurrence.Id}.");
        }

        return recurrenceDeadline.EffectiveDueDate;
    }
}
