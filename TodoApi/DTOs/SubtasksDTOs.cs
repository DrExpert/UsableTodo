namespace TodoApi.DTOs
{
    public sealed record TodoSubtaskDTO(
        int Id,
        string Title,
        bool IsCompleted,
        int SortOrder);

    public sealed record CreateSubtaskRequest(
        string Title,
        int? SortOrder = null);

    public sealed record UpdateSubtaskRequest(
        string? Title,
        bool? IsCompleted,
        int? SortOrder);
}
