using Microsoft.EntityFrameworkCore;
using TodoApi.Data;
using TodoApi.DTOs;
using TodoApi.Models;

namespace TodoApi.Services
{

    public sealed class TodoService(TodoDb db) : ITodoService
    {
        private readonly TodoDb _db = db;
        private const int characterLimit = 200;
        private const int subtaskTitleLimit = 150;

        private IQueryable<Todo> AccessibleTodos(int userId) =>
            _db.Todos.Where(t =>
            t.UserId == userId ||
            (t.TodoGroupId != null && 
            t.TodoGroup!.Members.Any(m => m.UserId == userId)));

        private Task<bool> IsMemberOfGroupAsync(int groupId, int userId) =>
            _db.TodoGroupMembers.AnyAsync(m => 
            m.TodoGroupId == groupId 
            && m.UserId == userId);

        private bool ValidateDateRange(DateOnly? startDate, DateOnly? dueDate)
        {
            if (startDate.HasValue && dueDate.HasValue && startDate.Value > dueDate.Value)
                return false;
            return true;
        }

        public async Task<List<TodoItemDTO>> GetAllTodosAsync(int userId)
        {
            return await AccessibleTodos(userId)
                .Select(t => new TodoItemDTO(t.Id, t.Name, t.IsComplete, t.TodoGroupId, t.StartDate, t.DueDate, t.Subtasks.Count(s => s.IsCompleted), t.Subtasks.Count))
                .ToListAsync();
        }

        public async Task<List<TodoItemDTO>> GetAllCompletedTodosAsync(int userId)
        {
            return await AccessibleTodos(userId)
                .Where(t => t.IsComplete)
                .Select(t => new TodoItemDTO(t.Id, t.Name, t.IsComplete, t.TodoGroupId, t.StartDate, t.DueDate, t.Subtasks.Count(s => s.IsCompleted), t.Subtasks.Count))
                .ToListAsync();
        }

        public async Task<TodoItemDTO?> GetTodoAsync(int id, int userId)
        {
            return await AccessibleTodos(userId)
                .Where(t => t.Id == id)
                .Select(t => new TodoItemDTO(t.Id, t.Name, t.IsComplete, t.TodoGroupId, t.StartDate, t.DueDate, t.Subtasks.Count(s => s.IsCompleted), t.Subtasks.Count))
                .FirstOrDefaultAsync();
        }

        public async Task<CreateTodoResult> CreateTodoAsync(TodoItemDTO todo, int userId)
        {
            if (!ValidateDateRange(todo.StartDate, todo.DueDate))
                return CreateTodoResult.Invalid("Invalid dates, task cannot start after it ends.");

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
                TodoGroupId = todo.TodoGroupId,
                StartDate = todo.StartDate,
                DueDate = todo.DueDate
            };

            _db.Todos.Add(todoItem);
            await _db.SaveChangesAsync();

            return CreateTodoResult.Success(new TodoItemDTO(todoItem.Id, todoItem.Name, todoItem.IsComplete, todoItem.TodoGroupId, todoItem.StartDate, todoItem.DueDate, 0, 0));
        }

        public async Task<UpdateResult> PutTodoAsync(int id, TodoItemDTO inputTodo, int userId)
        {
            if (!ValidateDateRange(inputTodo.StartDate, inputTodo.DueDate))
                return UpdateResult.InvalidInput;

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
            todo.StartDate = inputTodo.StartDate;
            todo.DueDate = inputTodo.DueDate;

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

            if (inputTodo.ClearDates)
            {
                todo.StartDate = null;
                todo.DueDate = null;
            }
            else
            {
                var nextStartDate = inputTodo.StartDate ?? todo.StartDate;
                var nextDueDate = inputTodo.DueDate ?? todo.DueDate;

                if (!ValidateDateRange(nextStartDate, nextDueDate))
                    return UpdateResult.InvalidInput;

                todo.StartDate = nextStartDate;
                todo.DueDate = nextDueDate;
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

        public async Task<List<TodoSubtaskDTO>?> GetSubtasksAsync(int todoId, int userId)
        {
            var hasAccess = await AccessibleTodos(userId)
                .AnyAsync(t => t.Id == todoId);

            if (!hasAccess)
                return null;

            return await _db.TodoSubtasks
                .Where(s => s.TodoId == todoId)
                .OrderBy(s => s.SortOrder)
                .ThenBy(s => s.Id)
                .Select(s => new TodoSubtaskDTO(
                    s.Id,
                    s.Title,
                    s.IsCompleted,
                    s.SortOrder))
                .ToListAsync();
        }

        public async Task<(SubtaskResult Result, TodoSubtaskDTO? Subtask)> AddSubtaskAsync(
            int todoId,
            CreateSubtaskRequest request,
            int userId)
        {
            var hasAccess = await AccessibleTodos(userId)
                .AnyAsync(t => t.Id == todoId);

            if (!hasAccess)
                return (SubtaskResult.NotFound, null);

            var trimmedTitle = request.Title?.Trim() ?? string.Empty;
            if (trimmedTitle.Length == 0 || trimmedTitle.Length > subtaskTitleLimit)
                return (SubtaskResult.InvalidInput, null);

            int sortOrder;
            if (request.SortOrder is int explicitOrder)
            {
                sortOrder = explicitOrder;
            }
            else
            {
                var maxOrder = await _db.TodoSubtasks
                    .Where(s => s.TodoId == todoId)
                    .Select(s => (int?)s.SortOrder)
                    .MaxAsync();

                sortOrder = (maxOrder ?? -1) + 1;
            }

            var subtask = new TodoSubtask
            {
                TodoId = todoId,
                Title = trimmedTitle,
                IsCompleted = false,
                SortOrder = sortOrder
            };

            _db.TodoSubtasks.Add(subtask);
            await _db.SaveChangesAsync();

            var dto = new TodoSubtaskDTO(
                subtask.Id,
                subtask.Title,
                subtask.IsCompleted,
                subtask.SortOrder);

            return (SubtaskResult.Success, dto);
        }

        public async Task<SubtaskResult> UpdateSubtaskAsync(
            int todoId,
            int subtaskId,
            UpdateSubtaskRequest request,
            int userId)
        {
            var hasAccess = await AccessibleTodos(userId)
                .AnyAsync(t => t.Id == todoId);

            if (!hasAccess)
                return SubtaskResult.NotFound;

            var subtask = await _db.TodoSubtasks
                .FirstOrDefaultAsync(s => s.Id == subtaskId && s.TodoId == todoId);

            if (subtask is null)
                return SubtaskResult.NotFound;

            if (request.Title is not null)
            {
                var trimmedTitle = request.Title.Trim();
                if (trimmedTitle.Length == 0 || trimmedTitle.Length > subtaskTitleLimit)
                    return SubtaskResult.InvalidInput;

                subtask.Title = trimmedTitle;
            }

            if (request.IsCompleted is bool isCompleted)
                subtask.IsCompleted = isCompleted;

            if (request.SortOrder is int sortOrder)
                subtask.SortOrder = sortOrder;

            await _db.SaveChangesAsync();
            return SubtaskResult.Success;
        }

        public async Task<bool> DeleteSubtaskAsync(int todoId, int subtaskId, int userId)
        {
            var hasAccess = await AccessibleTodos(userId)
                .AnyAsync(t => t.Id == todoId);

            if (!hasAccess)
                return false;

            var subtask = await _db.TodoSubtasks
                .FirstOrDefaultAsync(s => s.Id == subtaskId && s.TodoId == todoId);

            if (subtask is null)
                return false;

            _db.TodoSubtasks.Remove(subtask);
            await _db.SaveChangesAsync();
            return true;
        }
    }
}
