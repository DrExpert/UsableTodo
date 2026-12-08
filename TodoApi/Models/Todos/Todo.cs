using System.ComponentModel.DataAnnotations;
using TodoApi.Models.Auth;
using TodoApi.Models.TodoGroups;
using TodoApi.Models.Todos.Recurrence;

namespace TodoApi.Models.Todos;

public enum RecurrenceType
{
    None = 0,
    Daily = 1,
    Weekly = 2,
    Monthly = 3,
    Interval = 4,
    DayOfMonth = 5
}

public enum RecurrenceAnchorMode
{
    FromSchedule = 0,
    FromCompletion = 1
}

public enum OverdueBehavior
{
    Sticky = 0,
    AutoSpawn = 1
}

public class Todo
{
    public int Id { get; set; }
    public Guid TaskDefinitionKey { get; set; } = Guid.NewGuid();
    public Guid TaskInstanceKey { get; set; } = Guid.NewGuid();
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;
    [MaxLength(4000)]
    public string? Description { get; set; }
    public bool IsComplete { get; set; }
    public int UserId { get; set; }
    public User User { get; set; } = null!;

    public int? TodoGroupId { get; set; }
    public TodoGroup? TodoGroup { get; set; }

    public DateOnly? StartDate { get; set; }
    public DateOnly? DueDate { get; set; }

    public RecurrenceOccurrence? RecurrenceOccurrence { get; set; }

    public List<TodoSubtask> Subtasks { get; set; } = [];
    public List<TodoAttachment> Attachments { get; set; } = [];

    public DateTimeOffset? ArchivedAtUtc { get; set; }

}
