using Microsoft.EntityFrameworkCore;
using TodoApi.Data;
using TodoApi.DTOs;
namespace TodoApi.Services
{

    public sealed class TodoService(TodoDb db) : ITodoService
    {
        private readonly TodoDb _db = db;
        private const int characterLimit = 200;

        private IQueryable<Todo> AccessibleTodos(int userId) =>
            _db.Todos.Where(t =>
            t.UserId == userId ||
            (t.TodoGroupId != null && 
            t.TodoGroup!.Members.Any(m => m.UserId == userId)));

        private Task<bool> IsMemberOfGroupAsync(int groupId, int userId) =>
            _db.TodoGroupMembers.AnyAsync(m => 
            m.TodoGroupId == groupId 
            && m.UserId == userId);

        public async Task<List<TodoItemDTO>> GetAllTodosAsync(int userId)
        {
            return await AccessibleTodos(userId)
                .Select(t => new TodoItemDTO(t.Id, t.Name, t.IsComplete, t.TodoGroupId))
                .ToListAsync();
        }

        public async Task<List<TodoItemDTO>> GetAllCompletedTodosAsync(int userId)
        {
            return await AccessibleTodos(userId)
                .Where(t => t.IsComplete)
                .Select(t => new TodoItemDTO(t.Id, t.Name, t.IsComplete, t.TodoGroupId))
                .ToListAsync();
        }

        public async Task<TodoItemDTO?> GetTodoAsync(int id, int userId)
        {
            return await AccessibleTodos(userId)
                .Where(t => t.Id == id)
                .Select(t => new TodoItemDTO(t.Id, t.Name, t.IsComplete, t.TodoGroupId))
                .FirstOrDefaultAsync();
        }

        public async Task<CreateTodoResult> CreateTodoAsync(TodoItemDTO todo, int userId)
        {

            var trimmed = todo.Name?.Trim() ?? string.Empty;
            
            if (trimmed.Length == 0 ) return CreateTodoResult.Invalid("Name cannot be empty");
            if (trimmed.Length > characterLimit) return CreateTodoResult.Invalid("Name exceeds character limit");
            if (todo.TodoGroupId is int groupId)
            {
                if (!await IsMemberOfGroupAsync(groupId, userId)) return CreateTodoResult.Invalid("User is not part of that group.");

            }
            var todoItem = new Todo
            {
                Name = trimmed,
                IsComplete = todo.IsComplete,
                UserId = userId,
                TodoGroupId = todo.TodoGroupId
            };

            _db.Todos.Add(todoItem);
            await _db.SaveChangesAsync();

            return CreateTodoResult.Success(new TodoItemDTO(todoItem.Id, todoItem.Name, todoItem.IsComplete, todoItem.TodoGroupId));
        }

        public async Task<UpdateResult> PutTodoAsync(int id, TodoItemDTO inputTodo, int userId)
        {
            if (inputTodo.TodoGroupId is int groupId)
            {
                if (!await IsMemberOfGroupAsync(groupId, userId)) return UpdateResult.InvalidInput;
            }
            var todo = await AccessibleTodos(userId).FirstOrDefaultAsync(t => t.Id == id);
            if (todo is null) return UpdateResult.NotFound;

            var trimmed = inputTodo.Name?.Trim() ?? string.Empty;
            
            if (trimmed.Length == 0 || trimmed.Length > characterLimit) 
                return UpdateResult.InvalidInput;

            todo.Name = trimmed;
            todo.IsComplete = inputTodo.IsComplete;
            todo.TodoGroupId = inputTodo.TodoGroupId;

            await _db.SaveChangesAsync();

            return UpdateResult.Success;
        }

        public async Task<UpdateResult> PatchTodoAsync(int id, TodoPatchDTO inputTodo, int userId)
        {
            var todo = await AccessibleTodos(userId).FirstOrDefaultAsync(t => t.Id == id);
            if (todo is null) return UpdateResult.NotFound;

            string? trimmed = null;

            if (inputTodo.Name is not null)
            {
                trimmed = inputTodo.Name?.Trim() ?? string.Empty;
            
                if (trimmed.Length == 0 || trimmed.Length > characterLimit) 
                    return UpdateResult.InvalidInput;
            }
            

            if (trimmed is not null) todo.Name = trimmed;
            if (inputTodo.IsComplete is bool isComplete) todo.IsComplete = isComplete;
            if (inputTodo.TodoGroupId is int groupId)
            {
                if (!await IsMemberOfGroupAsync(groupId, userId)) return UpdateResult.InvalidInput;
                todo.TodoGroupId = groupId;
            }

            await _db.SaveChangesAsync();
            return UpdateResult.Success;
        }

        public async Task<bool> DeleteTodoAsync(int id, int userId)
        {
            if (await AccessibleTodos(userId).FirstOrDefaultAsync(t => t.Id == id) is Todo todo)
            {
                _db.Todos.Remove(todo);
                await _db.SaveChangesAsync();
                return true;
            }

            return false;
        }
    }
}
