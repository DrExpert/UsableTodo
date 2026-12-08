namespace TodoApi.Models.Todos.History;

public enum TaskOutcomeEventType
{
    Completed = 0,
    CompletedOnTime = 1,
    CompletedLate = 2,
    Missed = 3,
    SkippedByScheduler = 4,
    SkippedByPolicy = 5,
    Cancelled = 6
}

/// <summary>
/// Immutable record of an outcome for one task instance. Snapshot fields keep
/// history useful after a task or its group has been renamed or deleted.
/// </summary>
public sealed class TaskOutcomeEvent
{
    public int Id { get; set; }

    public Guid TaskDefinitionKey { get; set; }
    public Guid TaskInstanceKey { get; set; }

    public int UserId { get; set; }
    public int? TodoIdSnapshot { get; set; }
    public int? RecurringSeriesIdSnapshot { get; set; }

    public string TaskNameSnapshot { get; set; } = string.Empty;
    public string? TaskDescriptionSnapshot { get; set; }
    public int? TodoGroupIdSnapshot { get; set; }
    public string? TodoGroupNameSnapshot { get; set; }

    public TaskOutcomeEventType Type { get; set; }
    public DateOnly EventDate { get; set; }
    public DateOnly? DueDateSnapshot { get; set; }
    public DateTimeOffset RecordedAtUtc { get; set; }
    public DateTimeOffset? CompletedAtUtc { get; set; }
    public int? DaysLate { get; set; }

    public int CompletedSubtasksCount { get; set; }
    public int SubtasksCount { get; set; }
    public bool IsAggregated { get; set; }
}
