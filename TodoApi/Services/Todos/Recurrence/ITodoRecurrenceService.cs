using TodoApi.Models.Todos;

namespace TodoApi.Services.Todos.Recurrence;

public interface ITodoRecurrenceService
{
    bool ValidateConfig(
    RecurrenceType type,
    int? interval,
    int? dayOfMonth,
    RecurrenceAnchorMode? anchorMode,
    OverdueBehavior? overdueBehavior);

    Task ApplyConfigAsync(
        Todo todo,
        RecurrenceType type,
        RecurrenceAnchorMode? anchorMode,
        OverdueBehavior? overdueBehavior,
        int? interval,
        int? dayOfMonth,
        DateOnly? endDate);

    bool ValidateOccurrenceDeadline(
        DateOnly scheduledDate,
        DateOnly? dueDate,
        RecurrenceType type,
        int? interval,
        int? dayOfMonth);
}
