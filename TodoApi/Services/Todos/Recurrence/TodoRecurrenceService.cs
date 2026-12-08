using Microsoft.EntityFrameworkCore;
using TodoApi.Data;
using TodoApi.Services.RecurringTasks;
using TodoApi.Models.Todos;
using TodoApi.Models.Todos.Recurrence;

namespace TodoApi.Services.Todos.Recurrence;

public sealed class TodoRecurrenceService(TodoDb db, TimeProvider timeProvider)
    : ITodoRecurrenceService
{
    private readonly TodoDb _db = db;
    private readonly TimeProvider _timeProvider = timeProvider;

    public bool ValidateConfig(
    RecurrenceType type,
    int? interval,
    int? dayOfMonth,
    RecurrenceAnchorMode? anchorMode,
    OverdueBehavior? overdueBehavior)
    {
        if (!Enum.IsDefined(type))
            return false;

        if (anchorMode.HasValue && !Enum.IsDefined(anchorMode.Value))
            return false;

        if (overdueBehavior.HasValue && !Enum.IsDefined(overdueBehavior.Value))
            return false;

        if (type == RecurrenceType.Interval && interval is not > 0)
            return false;

        if (type == RecurrenceType.DayOfMonth && dayOfMonth is not (>= 1 and <= 31))
            return false;

        return true;
    }

    public async Task ApplyConfigAsync(
        Todo todo,
        RecurrenceType type,
        RecurrenceAnchorMode? anchorMode,
        OverdueBehavior? overdueBehavior,
        int? interval,
        int? dayOfMonth,
        DateOnly? endDate)
    {
        var series = todo.RecurrenceOccurrence?.RecurringSeries;

        if (type == RecurrenceType.None)
        {
            if (series is not null)
                series.IsActive = false;
            return;
        }

        var today = DateOnly.FromDateTime(_timeProvider.GetLocalNow().DateTime);

        if (series is null)
        {
            var firstScheduledDate = todo.StartDate ?? today;
            var nextScheduledDate = RecurrenceDateCalculator.Next(
                type,
                firstScheduledDate,
                interval,
                dayOfMonth);

            series = new RecurringSeries
            {
                TaskDefinitionKey = todo.TaskDefinitionKey,
                NextScheduledDate = nextScheduledDate
            };

            ApplyConfig(series, type, anchorMode, overdueBehavior, interval, dayOfMonth, endDate);

            var occurrence = new RecurrenceOccurrence
            {
                RecurringSeries = series,
                TaskInstanceKey = todo.TaskInstanceKey,
                ScheduledDate = firstScheduledDate,
                Status = todo.IsComplete
                    ? RecurrenceOccurrenceStatus.Completed
                    : RecurrenceOccurrenceStatus.Pending,
                CompletedAtUtc = todo.IsComplete ? _timeProvider.GetUtcNow() : null,
                Todo = todo
            };

            series.Occurrences.Add(occurrence);
            todo.RecurrenceOccurrence = occurrence;
            _db.RecurringSeries.Add(series);
            return;
        }

        // Zachowujemy utworzone wystąpienia. Nowa reguła obowiązuje
        // dla terminu po najnowszym z nich.
        var latestOccurrence = await _db.RecurrenceOccurrences
            .Where(occurrence => occurrence.RecurringSeriesId == series.Id)
            .OrderByDescending(occurrence => occurrence.ScheduledDate)
            .FirstOrDefaultAsync();

        var scheduleBaseDate = latestOccurrence?.ScheduledDate ?? today;
        series.NextScheduledDate = RecurrenceDateCalculator.Next(
            type,
            scheduleBaseDate,
            interval,
            dayOfMonth);

        ApplyConfig(series, type, anchorMode, overdueBehavior, interval, dayOfMonth, endDate);
    }

    private static void ApplyConfig(
        RecurringSeries series,
        RecurrenceType type,
        RecurrenceAnchorMode? anchorMode,
        OverdueBehavior? overdueBehavior,
        int? interval,
        int? dayOfMonth,
        DateOnly? endDate)
    {
        var defaults = GetDefaultSettings(type);

        series.RecurrenceType = type;
        series.AnchorMode = anchorMode ?? defaults.Anchor;
        series.OverdueBehavior = overdueBehavior ?? defaults.Overdue;
        series.RecurrenceInterval = type == RecurrenceType.Interval ? interval : null;
        series.RecurrenceDayOfMonth = type == RecurrenceType.DayOfMonth ? dayOfMonth : null;
        series.EndDate = endDate;
        series.IsActive = endDate is null || series.NextScheduledDate <= endDate;
    }

    public bool ValidateOccurrenceDeadline(
        DateOnly scheduledDate,
        DateOnly? dueDate,
        RecurrenceType type,
        int? interval,
        int? dayOfMonth)
    {
        if (type == RecurrenceType.None)
            return true;

        return RecurrenceDeadlinePolicy.TryGetDeadline(
            scheduledDate,
            dueDate,
            type,
            interval,
            dayOfMonth,
            out _);
    }

    private static (RecurrenceAnchorMode Anchor, OverdueBehavior Overdue) GetDefaultSettings(
        RecurrenceType type) =>
        type switch
        {
            RecurrenceType.Daily => (RecurrenceAnchorMode.FromSchedule, OverdueBehavior.AutoSpawn),
            RecurrenceType.Weekly => (RecurrenceAnchorMode.FromSchedule, OverdueBehavior.AutoSpawn),
            RecurrenceType.Monthly => (RecurrenceAnchorMode.FromSchedule, OverdueBehavior.Sticky),
            RecurrenceType.Interval => (RecurrenceAnchorMode.FromCompletion, OverdueBehavior.Sticky),
            RecurrenceType.DayOfMonth => (RecurrenceAnchorMode.FromSchedule, OverdueBehavior.Sticky),
            _ => (RecurrenceAnchorMode.FromSchedule, OverdueBehavior.Sticky)
        };

}
