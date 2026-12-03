namespace TodoApi.DTOs
{
    public sealed record TodoItemDTO(
        int Id,
        string Name,
        bool IsComplete,
        int? TodoGroupId = null,
        DateOnly? StartDate = null,
        DateOnly? DueDate = null,
        int CompletedSubtasksCount = 0,
        int SubtasksCount = 0);

    public sealed record TodoDetailsDTO(
        int Id,
        string Name,
        bool IsComplete,
        int? TodoGroupId,
        DateOnly? StartDate,
        DateOnly? DueDate,
        List<TodoSubtaskDTO> Subtasks);

    public sealed record TodoPatchDTO(
        string? Name = null,
        bool? IsComplete = null,
        int? TodoGroupId = null,
        DateOnly? StartDate = null,
        DateOnly? DueDate = null,
        bool ClearDates = false);
}
