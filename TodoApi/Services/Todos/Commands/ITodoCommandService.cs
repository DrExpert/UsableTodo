using TodoApi.DTOs;
using TodoApi.Services.Todos;

namespace TodoApi.Services.Todos.Commands;

public interface ITodoCommandService
{
    Task<CreateTodoResult> CreateTodoAsync(CreateTodoRequest todo, int userId);
    Task<UpdateResult> PutTodoAsync(int id, ReplaceTodoRequest inputTodo, int userId);
    Task<UpdateResult> PatchTodoAsync(int id, TodoPatchDTO inputTodo, int userId);
}
