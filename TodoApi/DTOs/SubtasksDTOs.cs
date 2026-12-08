namespace TodoApi.DTOs;

public sealed record TodoSubtaskDTO(
    int Id,
    string Title,
    bool IsCompleted,
    int SortOrder,
    string? Description = null);

public sealed record CreateSubtaskRequest(
    string Title,
    int? SortOrder = null,
    string? Description = null);

public sealed record UpdateSubtaskRequest(
    string? Title = null,
    bool? IsCompleted = null,
    int? SortOrder = null,
    string? Description = null,
    bool ClearDescription = false);
