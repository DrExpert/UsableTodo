using TodoApi.Models.Todos;

namespace TodoApi.DTOs;

public sealed record TodoItemDTO(
    int Id,
    string Name,
    bool IsComplete,
    int? TodoGroupId = null,
    DateOnly? StartDate = null,
    DateOnly? DueDate = null,
    int CompletedSubtasksCount = 0,
    int SubtasksCount = 0,
    RecurrenceType RecurrenceType = RecurrenceType.None,
    RecurrenceAnchorMode? RecurrenceAnchorMode = null,
    OverdueBehavior? OverdueBehavior = null,
    int? RecurrenceInterval = null,
    int? RecurrenceDayOfMonth = null,
    DateOnly? RecurrenceEndDate = null,
    string? Description = null,
    DateOnly? ScheduledDate = null);

public sealed record CreateTodoRequest(
    string Name,
    bool IsComplete = false,
    int? TodoGroupId = null,
    DateOnly? StartDate = null,
    DateOnly? DueDate = null,
    RecurrenceType RecurrenceType = RecurrenceType.None,
    RecurrenceAnchorMode? RecurrenceAnchorMode = null,
    OverdueBehavior? OverdueBehavior = null,
    int? RecurrenceInterval = null,
    int? RecurrenceDayOfMonth = null,
    DateOnly? RecurrenceEndDate = null,
    string? Description = null);

public sealed record ReplaceTodoRequest(
    string Name,
    bool IsComplete,
    int? TodoGroupId = null,
    DateOnly? StartDate = null,
    DateOnly? DueDate = null,
    RecurrenceType RecurrenceType = RecurrenceType.None,
    RecurrenceAnchorMode? RecurrenceAnchorMode = null,
    OverdueBehavior? OverdueBehavior = null,
    int? RecurrenceInterval = null,
    int? RecurrenceDayOfMonth = null,
    DateOnly? RecurrenceEndDate = null,
    string? Description = null);

public sealed record TodoPageDTO(
    List<TodoItemDTO> Items,
    int? NextAfterId);

public sealed record ScheduledOccurrencePreviewDTO(
    int RecurringSeriesId,
    string Name,
    string? Description,
    int? TodoGroupId,
    DateOnly ScheduledDate,
    DateOnly? DueDate,
    RecurrenceType RecurrenceType);

public sealed record TodoPatchDTO(
    string? Name = null,
    bool? IsComplete = null,
    int? TodoGroupId = null,
    DateOnly? StartDate = null,
    DateOnly? DueDate = null,
    bool ClearDates = false,
    RecurrenceType? RecurrenceType = null,
    RecurrenceAnchorMode? RecurrenceAnchorMode = null,
    OverdueBehavior? OverdueBehavior = null,
    int? RecurrenceInterval = null,
    int? RecurrenceDayOfMonth = null,
    DateOnly? RecurrenceEndDate = null,
    bool ClearRecurrence = false,
    bool ClearRecurrenceEndDate = false,
    bool ClearTodoGroup = false,
    string? Description = null,
    bool ClearDescription = false,
    DateOnly? CompletedOn = null);
