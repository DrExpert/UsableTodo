using TodoApi.Models.Todos;

namespace TodoApi.Models.Todos.Recurrence;

public class RecurringSeries
{
    public int Id  { get; set; }
    public Guid TaskDefinitionKey { get; set; } = Guid.NewGuid();
    public RecurrenceType RecurrenceType { get; set; }
    public RecurrenceAnchorMode AnchorMode { get; set; }
    public OverdueBehavior OverdueBehavior { get; set; }

    public int? RecurrenceInterval { get; set; }
    public int? RecurrenceDayOfMonth { get; set; }
    public DateOnly? EndDate {  get; set; }

    public DateOnly NextScheduledDate { get; set; }
    public DateOnly? LastProcessedDate { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<RecurrenceOccurrence> Occurrences { get; set; } = [];
}

public enum RecurrenceOccurrenceStatus
{
    Pending = 0,
    Completed = 1,
    Skipped = 2,
    Cancelled = 3
}

public class RecurrenceOccurrence
{
    public int Id { get; set; }
    public Guid TaskInstanceKey { get; set; } = Guid.NewGuid();

    public int RecurringSeriesId { get; set; }
    public RecurringSeries RecurringSeries { get; set; } = null!;

    public DateOnly ScheduledDate { get; set; }

    public RecurrenceOccurrenceStatus Status { get; set; }

    public int? TodoId { get; set; }
    public Todo? Todo { get; set; }

    public DateTimeOffset? OverdueRecordedAtUtc { get; set; }
    public DateTimeOffset? CompletedAtUtc { get; set; }
    public DateTimeOffset? SkippedAtUtc { get; set; }
    public DateTimeOffset? CancelledAtUtc { get; set; }
}
