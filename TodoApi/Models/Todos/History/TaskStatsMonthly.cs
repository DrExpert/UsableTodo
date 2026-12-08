namespace TodoApi.Models.Todos.History;

public sealed class TaskStatsMonthly
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public Guid TaskDefinitionKey { get; set; }
    public int Year { get; set; }
    public int Month { get; set; }
    public int GroupKey { get; set; }
    public int? TodoGroupIdSnapshot { get; set; }
    public string TodoGroupNameSnapshot { get; set; } = string.Empty;
    public string TaskNameSnapshot { get; set; } = string.Empty;
    public TaskOutcomeEventType Type { get; set; }
    public int EventCount { get; set; }
    public int TotalDaysLate { get; set; }
}
