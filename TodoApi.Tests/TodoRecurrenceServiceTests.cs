using Microsoft.EntityFrameworkCore;
using TodoApi.Data;
using TodoApi.Models.Todos;
using TodoApi.Services.Todos.Recurrence;

namespace TodoApi.Tests;

public sealed class TodoRecurrenceServiceTests
{
    [Theory]
    [InlineData((int)RecurrenceType.Daily, null, null, null, null, true)]
    [InlineData((int)RecurrenceType.Interval, 0, null, null, null, false)]
    [InlineData((int)RecurrenceType.Interval, 3, null, null, null, true)]
    [InlineData((int)RecurrenceType.DayOfMonth, null, 0, null, null, false)]
    [InlineData((int)RecurrenceType.DayOfMonth, null, 31, null, null, true)]
    [InlineData(999, null, null, null, null, false)]
    [InlineData((int)RecurrenceType.Daily, null, null, 999, null, false)]
    [InlineData((int)RecurrenceType.Daily, null, null, null, 999, false)]
    public void ValidateConfig_checks_recurrence_type_and_options(
        int type,
        int? interval,
        int? dayOfMonth,
        int? anchor,
        int? overdue,
        bool expected)
    {
        using var db = CreateDbContext();
        var service = new TodoRecurrenceService(db, TimeProvider.System);

        var result = service.ValidateConfig(
            (RecurrenceType)type,
            interval,
            dayOfMonth,
            anchor.HasValue ? (RecurrenceAnchorMode)anchor.Value : null,
            overdue.HasValue ? (OverdueBehavior)overdue.Value : null);

        Assert.Equal(expected, result);
    }

    [Fact]
    public void ValidateOccurrenceDeadline_allows_due_date_on_the_scheduled_day()
    {
        using var db = CreateDbContext();
        var service = new TodoRecurrenceService(db, TimeProvider.System);

        var result = service.ValidateOccurrenceDeadline(
            new DateOnly(2026, 1, 1),
            new DateOnly(2026, 1, 1),
            RecurrenceType.Daily,
            null,
            null);

        Assert.True(result);
    }

    [Theory]
    [InlineData(2026, 1, 1, 2025, 12, 31)]
    [InlineData(2026, 1, 1, 2026, 1, 2)]
    public void ValidateOccurrenceDeadline_rejects_dates_outside_the_occurrence_window(
        int scheduledYear,
        int scheduledMonth,
        int scheduledDay,
        int dueYear,
        int dueMonth,
        int dueDay)
    {
        using var db = CreateDbContext();
        var service = new TodoRecurrenceService(db, TimeProvider.System);

        var result = service.ValidateOccurrenceDeadline(
            new DateOnly(scheduledYear, scheduledMonth, scheduledDay),
            new DateOnly(dueYear, dueMonth, dueDay),
            RecurrenceType.Daily,
            null,
            null);

        Assert.False(result);
    }

    [Fact]
    public void ValidateOccurrenceDeadline_uses_the_previous_day_when_due_date_is_omitted()
    {
        using var db = CreateDbContext();
        var service = new TodoRecurrenceService(db, TimeProvider.System);

        var result = service.ValidateOccurrenceDeadline(
            new DateOnly(2026, 1, 1),
            null,
            RecurrenceType.Daily,
            null,
            null);

        Assert.True(result);
    }

    [Fact]
    public void ValidateOccurrenceDeadline_handles_month_end_for_day_of_month_series()
    {
        using var db = CreateDbContext();
        var service = new TodoRecurrenceService(db, TimeProvider.System);

        var dayBeforeNextSlot = service.ValidateOccurrenceDeadline(
            new DateOnly(2026, 1, 31),
            new DateOnly(2026, 2, 27),
            RecurrenceType.Monthly,
            null,
            null);
        var nextSlot = service.ValidateOccurrenceDeadline(
            new DateOnly(2026, 1, 31),
            new DateOnly(2026, 2, 28),
            RecurrenceType.Monthly,
            null,
            null);

        Assert.True(dayBeforeNextSlot);
        Assert.False(nextSlot);
    }

    private static TodoDb CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<TodoDb>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new TodoDb(options);
    }
}
