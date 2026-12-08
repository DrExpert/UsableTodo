using TodoApi.Models.Todos;

namespace TodoApi.Services.RecurringTasks;

internal readonly record struct RecurrenceDeadline(
    DateOnly NextSlotDate,
    DateOnly EffectiveDueDate);

internal static class RecurrenceDeadlinePolicy
{
    public static bool TryGetDeadline(
        DateOnly scheduledDate,
        DateOnly? explicitDueDate,
        RecurrenceType recurrenceType,
        int? recurrenceInterval,
        int? recurrenceDayOfMonth,
        out RecurrenceDeadline deadline)
    {
        var nextSlotDate = RecurrenceDateCalculator.Next(
            recurrenceType,
            scheduledDate,
            recurrenceInterval,
            recurrenceDayOfMonth);

        var effectiveDueDate = explicitDueDate ?? nextSlotDate.AddDays(-1);

        if (effectiveDueDate < scheduledDate || effectiveDueDate >= nextSlotDate)
        {
            deadline = default;
            return false;
        }

        deadline = new RecurrenceDeadline(nextSlotDate, effectiveDueDate);
        return true;
    }
}
