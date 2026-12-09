using TodoApi.DTOs;

namespace TodoApi.Services.Todos.Queries;

public interface ITodoQueryService
{
    Task<TodoPageDTO> GetActiveAndScheduledTodosAsync(int userId, int? afterId, int pageSize);
    Task<TodoPageDTO> GetActiveTodosAsync(int userId, int? afterId, int pageSize);
    Task<TodoPageDTO> GetOverdueTodosAsync(int userId, int? afterId, int pageSize);
    Task<TodoPageDTO> GetAllCompletedTodosAsync(int userId, int? afterId, int pageSize);
    Task<TodoPageDTO> GetArchivedTodosAsync(int userId, int? afterId, int pageSize);
    Task<TodoItemDTO?> GetTodoAsync(int id, int userId);
    Task<IReadOnlyList<ScheduledOccurrencePreviewDTO>> GetScheduledOccurrencePreviewsAsync(int userId);
}
