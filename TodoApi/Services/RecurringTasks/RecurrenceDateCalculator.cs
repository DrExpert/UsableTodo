using TodoApi.Models.Todos;

namespace TodoApi.Services.RecurringTasks;

internal static class RecurrenceDateCalculator
{
    public static DateOnly Next(
        RecurrenceType type,
        DateOnly baseDate,
        int? interval,
        int? dayOfMonth)
    {
        return type switch
        {
            RecurrenceType.Daily => baseDate.AddDays(1),
            RecurrenceType.Weekly => baseDate.AddDays(7),
            RecurrenceType.Monthly => baseDate.AddMonths(1),

            RecurrenceType.Interval when interval is > 0 =>
                baseDate.AddDays(interval.Value),

            RecurrenceType.DayOfMonth when dayOfMonth is >= 1 and <= 31 =>
                NextDayOfMonth(baseDate, dayOfMonth.Value),

            _ => throw new ArgumentOutOfRangeException(
                nameof(type),
                type,
                "Invalid recurrence configuration.")
        };
    }

    private static DateOnly NextDayOfMonth(DateOnly referenceDate, int targetDay)
    {
        var lastDay = DateTime.DaysInMonth(referenceDate.Year, referenceDate.Month);
        var candidate = new DateOnly(
            referenceDate.Year,
            referenceDate.Month,
            Math.Min(targetDay, lastDay));

        if (candidate > referenceDate)
            return candidate;

        var nextMonth = referenceDate.AddMonths(1);
        var nextMonthLastDay = DateTime.DaysInMonth(nextMonth.Year, nextMonth.Month);

        return new DateOnly(
            nextMonth.Year,
            nextMonth.Month,
            Math.Min(targetDay, nextMonthLastDay));
    }
}
