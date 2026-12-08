using Microsoft.EntityFrameworkCore;
using TodoApi.Data;
using TodoApi.Services.Todos;
using TodoApi.Models.TodoGroups;
using TodoApi.Models.Todos;
using TodoApi.Models.Todos.Recurrence;
using TodoApi.Services.Todos.History;

namespace TodoApi.Services.Todos.Archive;

public sealed class TodoArchiveService(
    TodoDb db,
    ITaskOutcomeService taskOutcomeService,
    TimeProvider timeProvider) : ITodoArchiveService
{
    private readonly TodoDb _db = db;
    private readonly ITaskOutcomeService _taskOutcomeService = taskOutcomeService;
    private readonly TimeProvider _timeProvider = timeProvider;
    private Task<bool> CanArchiveAsync(
        Todo todo,
        int userId,
        CancellationToken cancellationToken)
    {
        if (todo.TodoGroupId is not int groupId)
            return Task.FromResult(todo.UserId == userId);

        return _db.TodoGroupMembers.AnyAsync(member =>
            member.TodoGroupId == groupId &&
            member.UserId == userId &&
            member.Role == GroupRole.Owner,
            cancellationToken);
    }

    public async Task<TodoArchiveResult> ArchiveTodoAsync(
        int id,
        int userId,
        CancellationToken cancellationToken)
    {
        var todo = await _db.AccessibleTodos(userId)
            .Include(t => t.RecurrenceOccurrence)
                .ThenInclude(o => o!.RecurringSeries)
            .FirstOrDefaultAsync(t => t.Id == id, cancellationToken);

        if (todo is null)
            return TodoArchiveResult.NotFound;

        if (!await CanArchiveAsync(todo, userId, cancellationToken))
            return TodoArchiveResult.Forbidden;

        if (todo.ArchivedAtUtc is not null)
            return TodoArchiveResult.Success;

        var now = _timeProvider.GetUtcNow();
        var today = DateOnly.FromDateTime(_timeProvider.GetLocalNow().DateTime);

        await using var transaction =
            await _db.Database.BeginTransactionAsync(cancellationToken);

        todo.ArchivedAtUtc = now;

        if (!todo.IsComplete)
        {
            await _taskOutcomeService.RecordCancelledAsync(todo, today, now, cancellationToken);

            if (todo.RecurrenceOccurrence is { Status: RecurrenceOccurrenceStatus.Pending } occurrence)
            {
                occurrence.Status = RecurrenceOccurrenceStatus.Cancelled;
                occurrence.CancelledAtUtc = now;

                var hasOtherActiveInstance = await _db.RecurrenceOccurrences.AnyAsync(other =>
                    other.RecurringSeriesId == occurrence.RecurringSeriesId &&
                    other.Id != occurrence.Id &&
                    other.Status == RecurrenceOccurrenceStatus.Pending &&
                    other.Todo != null &&
                    other.Todo.ArchivedAtUtc == null &&
                    !other.Todo.IsComplete,
                    cancellationToken);

                if (!hasOtherActiveInstance)
                    occurrence.RecurringSeries.IsActive = false;
            }
        }

        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return TodoArchiveResult.Success;
    }

    public async Task<TodoArchiveResult> RestoreTodoAsync(
        int id,
        int userId,
        CancellationToken cancellationToken)
    {
        var todo = await _db.AccessibleTodos(userId)
            .Include(t => t.RecurrenceOccurrence)
                .ThenInclude(o => o!.RecurringSeries)
            .FirstOrDefaultAsync(
                t => t.Id == id && t.ArchivedAtUtc != null,
                cancellationToken);

        if (todo is null)
            return TodoArchiveResult.NotFound;

        if (!await CanArchiveAsync(todo, userId, cancellationToken))
            return TodoArchiveResult.Forbidden;

        await using var transaction =
            await _db.Database.BeginTransactionAsync(cancellationToken);

        todo.ArchivedAtUtc = null;

        if (todo.RecurrenceOccurrence is
            { Status: RecurrenceOccurrenceStatus.Cancelled } occurrence)
        {
            occurrence.Status = RecurrenceOccurrenceStatus.Pending;
            occurrence.CancelledAtUtc = null;

            var hasOtherActiveInstance =
                await _db.RecurrenceOccurrences.AnyAsync(other =>
                    other.RecurringSeriesId == occurrence.RecurringSeriesId &&
                    other.Id != occurrence.Id &&
                    other.Status == RecurrenceOccurrenceStatus.Pending &&
                    other.Todo != null &&
                    other.Todo.ArchivedAtUtc == null &&
                    !other.Todo.IsComplete,
                    cancellationToken);

            var series = occurrence.RecurringSeries;
            var isWithinEndDate =
                series.EndDate is null ||
                series.NextScheduledDate <= series.EndDate.Value;

            if (!hasOtherActiveInstance && isWithinEndDate)
                series.IsActive = true;
        }

        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return TodoArchiveResult.Success;
    }
}
