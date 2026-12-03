using TodoApi.DTOs;

namespace TodoApi.Services
{
    public enum UpdateResult
    {
        Success,
        NotFound,
        InvalidInput
    }

    public sealed record CreateTodoResult(TodoItemDTO? Item, string? Error)
    {
        public static CreateTodoResult Success(TodoItemDTO item) => new(item, null);
        public static CreateTodoResult Invalid(string error) => new(null, error);
    }

    public interface ITodoService
    {
        Task<List<TodoItemDTO>> GetAllTodosAsync(int userId);
        Task<List<TodoItemDTO>> GetAllCompletedTodosAsync(int userId);
        Task<TodoItemDTO?> GetTodoAsync(int id, int userId);
        Task<CreateTodoResult> CreateTodoAsync(TodoItemDTO todo, int userId);
        Task<UpdateResult> PutTodoAsync(int id, TodoItemDTO inputTodo, int userId);
        Task<UpdateResult> PatchTodoAsync(int id, TodoPatchDTO inputTodo, int userId);
        Task<bool> DeleteTodoAsync(int id, int userId);
    }
}
