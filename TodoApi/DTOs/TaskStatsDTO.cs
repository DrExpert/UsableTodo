using TodoApi.Models.Todos.History;

namespace TodoApi.DTOs;

public sealed record TaskMonthlyStatsDTO(
    int Year,
    int Month,
    Guid TaskDefinitionKey,
    string TaskName,
    int? TodoGroupId,
    string? TodoGroupName,
    TaskOutcomeEventType Outcome,
    int Count,
    int TotalDaysLate);

public sealed record TaskOutcomeHistoryDTO(
    Guid TaskInstanceKey,
    string TaskName,
    TaskOutcomeEventType Outcome,
    DateOnly EventDate,
    DateOnly? DueDate,
    DateTimeOffset RecordedAtUtc,
    DateTimeOffset? CompletedAtUtc,
    int? DaysLate);
