using TodoApi.Data;
using Microsoft.EntityFrameworkCore;
using TodoApi.Services.RecurringTasks;
using TodoApi.Models.TodoGroups;
using TodoApi.Models.Todos;
using TodoApi.Models.Todos.History;
using TodoApi.Models.Todos.Recurrence;
using TodoApi.Services.Todos.History;

namespace TodoApi.Services.RecurringTasks;

public sealed class RecurringTaskService(
    TodoDb db,
    ITaskOutcomeService taskOutcomeService,
    TimeProvider timeProvider) : IRecurringTaskService
{
    private readonly TodoDb _db = db;
    private readonly TimeProvider _timeProvider = timeProvider;
    private readonly ITaskOutcomeService _taskOutcomeService = taskOutcomeService;

    public async Task OnTodoCompletedAsync(int todoId, DateOnly completedOn)
    {
        var occurrence = await _db.RecurrenceOccurrences
            .Include(o => o.RecurringSeries)
            .Include(o => o.Todo)
                .ThenInclude(t => t!.Subtasks)
            .SingleOrDefaultAsync(o => o.TodoId == todoId);

        // Zadanie niecykliczne nie ma wystąpienia.
        if (occurrence is null || occurrence.Todo is null)
            return;

        // Zabezpiecza przed ponowną obsługą tego samego ukończenia.
        if (occurrence.Status != RecurrenceOccurrenceStatus.Pending)
            return;

        occurrence.Status = RecurrenceOccurrenceStatus.Completed;
        occurrence.CompletedAtUtc = _timeProvider.GetUtcNow();

        var series = occurrence.RecurringSeries;
        if (!series.IsActive)
            return;

        var nextDate = series.AnchorMode == RecurrenceAnchorMode.FromCompletion
            ? RecurrenceDateCalculator.Next(series.RecurrenceType, completedOn, series.RecurrenceInterval, series.RecurrenceDayOfMonth)
            : series.NextScheduledDate;

        if (nextDate < completedOn)
            return;

        if (series.EndDate is DateOnly lastDate && nextDate > lastDate)
        {
            series.IsActive = false;
            return;
        }

        var sourceTodo = occurrence.Todo;
        if (sourceTodo is null)
            return;

        CreatePendingOccurrence(series, occurrence, sourceTodo, nextDate);
    }

    public async Task ProcessDailyAsync(
        DateOnly today,
        CancellationToken cancellationToken)
    {
        await using var transaction =
            await _db.Database.BeginTransactionAsync(cancellationToken);

        var overdueCandidates = await _db.RecurrenceOccurrences
            .Include(o => o.RecurringSeries)
            .Include(o => o.Todo)
                .ThenInclude(todo => todo!.TodoGroup)
            .Include(o => o.Todo)
                .ThenInclude(todo => todo!.Subtasks)
            .Where(o =>
                o.Status == RecurrenceOccurrenceStatus.Pending &&
                o.ScheduledDate < today &&
                o.Todo != null &&
                !o.Todo.IsComplete &&
                o.OverdueRecordedAtUtc == null &&
                !_db.TaskOutcomeEvents.Any(e =>
                    e.TaskInstanceKey == o.TaskInstanceKey &&
                    e.Type == TaskOutcomeEventType.Missed))
            .ToListAsync(cancellationToken);

        var detectedAt = _timeProvider.GetUtcNow();

        foreach (var occurrence in overdueCandidates)
        {
            var todo = occurrence.Todo!;
            var series = occurrence.RecurringSeries;

            if (!RecurrenceDeadlinePolicy.TryGetDeadline(
                occurrence.ScheduledDate,
                todo.DueDate,
                series.RecurrenceType,
                series.RecurrenceInterval,
                series.RecurrenceDayOfMonth,
                out var deadline))
            {
                continue;
            }

            if (deadline.EffectiveDueDate >= today)
                continue;

            occurrence.OverdueRecordedAtUtc = detectedAt;

            await _taskOutcomeService.RecordMissedAsync(
                todo,
                deadline.EffectiveDueDate,
                detectedAt,
                cancellationToken);
        }

        var seriesToProcess = await _db.RecurringSeries
            .Where(s => s.IsActive && s.NextScheduledDate <= today)
            .ToListAsync(cancellationToken);

        var seriesIds = seriesToProcess.Select(series => series.Id).ToArray();
        var templateDates = _db.RecurrenceOccurrences
            .Where(occurrence => seriesIds.Contains(occurrence.RecurringSeriesId) &&
                occurrence.TodoId != null)
            .GroupBy(occurrence => occurrence.RecurringSeriesId)
            .Select(group => new
            {
                SeriesId = group.Key,
                ScheduledDate = group.Max(occurrence => occurrence.ScheduledDate)
            });

        var templates = seriesIds.Length == 0
            ? new Dictionary<int, RecurrenceOccurrence>()
            : await (from occurrence in _db.RecurrenceOccurrences
                join latest in templateDates
                    on new { occurrence.RecurringSeriesId, occurrence.ScheduledDate }
                    equals new { RecurringSeriesId = latest.SeriesId, latest.ScheduledDate }
                where occurrence.TodoId != null
                select occurrence)
                .Include(occurrence => occurrence.Todo)
                    .ThenInclude(todo => todo!.TodoGroup)
                .Include(occurrence => occurrence.Todo)
                    .ThenInclude(todo => todo!.Subtasks)
                .ToDictionaryAsync(occurrence => occurrence.RecurringSeriesId, cancellationToken);

        var pendingOpenOccurrences = seriesIds.Length == 0
            ? new List<RecurrenceOccurrence>()
            : await _db.RecurrenceOccurrences
                .Include(occurrence => occurrence.RecurringSeries)
                .Include(occurrence => occurrence.Todo)
                .Where(occurrence =>
                    seriesIds.Contains(occurrence.RecurringSeriesId) &&
                    occurrence.Status == RecurrenceOccurrenceStatus.Pending &&
                    occurrence.ScheduledDate < today &&
                    occurrence.Todo != null &&
                    !occurrence.Todo.IsComplete)
                .ToListAsync(cancellationToken);

        var seriesWithOverdueOpenTodos = pendingOpenOccurrences
            .Where(occurrence =>
            {
                var todo = occurrence.Todo!;

                return RecurrenceDeadlinePolicy.TryGetDeadline(
                           occurrence.ScheduledDate,
                           todo.DueDate,
                           occurrence.RecurringSeries.RecurrenceType,
                           occurrence.RecurringSeries.RecurrenceInterval,
                           occurrence.RecurringSeries.RecurrenceDayOfMonth,
                           out var deadline) &&
                       deadline.EffectiveDueDate < today;
            })
            .Select(occurrence => occurrence.RecurringSeriesId)
            .ToHashSet();

        foreach (var series in seriesToProcess)
        {
            var previousProcessedDate = series.LastProcessedDate;

            // Nie twórz Todo za minione terminy. Zapisz je jako Skipped
            // i przesuń wskaźnik aż do dziś lub daty przyszłej.
            while (series.NextScheduledDate < today)
            {
                if (series.EndDate is DateOnly skippedSlotEndDate &&
                    series.NextScheduledDate > skippedSlotEndDate)
                {
                    series.IsActive = false;
                    break;
                }

                var skippedDate = series.NextScheduledDate;
                var skipped = new RecurrenceOccurrence
                {
                    RecurringSeries = series,
                    TaskInstanceKey = Guid.NewGuid(),
                    ScheduledDate = skippedDate,
                    Status = RecurrenceOccurrenceStatus.Skipped,
                    SkippedAtUtc = detectedAt
                };

                series.Occurrences.Add(skipped);
                _db.RecurrenceOccurrences.Add(skipped);

                var templatesFound = templates.TryGetValue(series.Id, out var templateForSkip);
                if (templatesFound && templateForSkip?.Todo is Todo sourceForSkip)
                {
                    var skipType = previousProcessedDate == today.AddDays(-1)
                        ? TaskOutcomeEventType.SkippedByPolicy
                        : TaskOutcomeEventType.SkippedByScheduler;
                    await _taskOutcomeService.RecordSkippedAsync(
                        sourceForSkip,
                        series.TaskDefinitionKey,
                        skipped.TaskInstanceKey,
                        series.Id,
                        skippedDate,
                        skipType,
                        detectedAt,
                        cancellationToken);
                }

                series.NextScheduledDate = RecurrenceDateCalculator.Next(
                    series.RecurrenceType,
                    series.NextScheduledDate,
                    series.RecurrenceInterval,
                    series.RecurrenceDayOfMonth);
            }

            series.LastProcessedDate = today;

            if (series.EndDate is DateOnly currentSlotEndDate && series.NextScheduledDate > currentSlotEndDate)
            {
                series.IsActive = false;
                continue;
            }
            if (!series.IsActive || series.NextScheduledDate != today)
                continue;

            if (series.OverdueBehavior == OverdueBehavior.Sticky &&
                seriesWithOverdueOpenTodos.Contains(series.Id))
            {
                // Zostaw NextScheduledDate na dziś.
                // Przy następnym przebiegu, jeśli nadal będzie miniona,
                // ten termin zostanie zapisany jako Skipped.
                continue;
            }

            templates.TryGetValue(series.Id, out var currentTemplate);
            var sourceTodo = currentTemplate?.Todo;
            if (currentTemplate is null || sourceTodo is null)
            {
                series.IsActive = false;
                continue;
            }
            CreatePendingOccurrence(series, currentTemplate, sourceTodo, today);
        }

        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    private void CreatePendingOccurrence(
        RecurringSeries series,
        RecurrenceOccurrence templateOccurrence,
        Todo sourceTodo,
        DateOnly scheduledDate)
    {

        var dayOffset = scheduledDate.DayNumber - templateOccurrence.ScheduledDate.DayNumber;

        DateOnly? ShiftDate(DateOnly? date) =>
            date is DateOnly value ? value.AddDays(dayOffset) : null;
        var nextTodo = new Todo
        {
            TaskDefinitionKey = series.TaskDefinitionKey,
            TaskInstanceKey = Guid.NewGuid(),
            Name = sourceTodo.Name,
            Description = sourceTodo.Description,
            IsComplete = false,
            UserId = sourceTodo.UserId,
            TodoGroupId = sourceTodo.TodoGroupId,
            StartDate = ShiftDate(sourceTodo.StartDate),
            DueDate = ShiftDate(sourceTodo.DueDate),

            Subtasks = sourceTodo.Subtasks
                .OrderBy(s => s.SortOrder)
                .ThenBy(s => s.Id)
                .Select(s => new TodoSubtask
                {
                    Title = s.Title,
                    Description = s.Description,
                    IsCompleted = false,
                    SortOrder = s.SortOrder
                })
                .ToList()
        };
        var nextOccurrence = new RecurrenceOccurrence
        {
            RecurringSeries = series,
            TaskInstanceKey = nextTodo.TaskInstanceKey,
            ScheduledDate = scheduledDate,
            Status = RecurrenceOccurrenceStatus.Pending,
            Todo = nextTodo
        };

        series.Occurrences.Add(nextOccurrence);
        nextTodo.RecurrenceOccurrence = nextOccurrence;
        _db.RecurrenceOccurrences.Add(nextOccurrence);

        series.NextScheduledDate = RecurrenceDateCalculator.Next(
            series.RecurrenceType,
            scheduledDate,
            series.RecurrenceInterval,
            series.RecurrenceDayOfMonth);

        if (series.EndDate is DateOnly seriesEnd
            && series.NextScheduledDate > seriesEnd)
        {
            series.IsActive = false;
        }
    }

}
