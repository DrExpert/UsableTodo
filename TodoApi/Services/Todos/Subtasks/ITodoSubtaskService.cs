using TodoApi.DTOs;

namespace TodoApi.Services.Todos.Subtasks;

public enum SubtaskResult
{
    Success,
    NotFound,
    InvalidInput
}

public interface ITodoSubtaskService
{
    Task<List<TodoSubtaskDTO>?> GetSubtasksAsync(int todoId, int userId);
    Task<(SubtaskResult Result, TodoSubtaskDTO? Subtask)> AddSubtaskAsync(
        int todoId,
        CreateSubtaskRequest request,
        int userId);
    Task<SubtaskResult> UpdateSubtaskAsync(
        int todoId,
        int subtaskId,
        UpdateSubtaskRequest request,
        int userId);
    Task<SubtaskResult> DeleteSubtaskAsync(int todoId, int subtaskId, int userId);
}
