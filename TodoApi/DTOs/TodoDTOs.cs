namespace TodoApi.DTOs
{
    public sealed record TodoItemDTO(int Id, string Name, bool IsComplete, int? TodoGroupId = null);
    public sealed record TodoPatchDTO(string? Name, bool? IsComplete, int? TodoGroupId = null);
}
