using Microsoft.EntityFrameworkCore;
using TodoApi.Data;
using TodoApi.DTOs;
using TodoApi.Models.TodoGroups;
using TodoApi.Models.Todos;
using TodoApi.Models.Todos.Recurrence;
using TodoApi.Services.Attachments;
using TodoApi.Services.Todos;
using TodoApi.Services.Todos.Completion;

namespace TodoApi.Services.Todos.Subtasks;

public sealed class TodoSubtaskService(
    TodoDb db,
    ITodoCompletionService todoCompletionService,
    IAttachmentStorage attachmentStorage,
    TimeProvider timeProvider,
    ILogger<TodoSubtaskService> logger) : ITodoSubtaskService
{
    private const int SubtaskTitleLimit = 150;

    public async Task<List<TodoSubtaskDTO>?> GetSubtasksAsync(int todoId, int userId)
    {
        var todo = await GetAccessibleTodoAsync(todoId, userId);
        if (todo is null)
            return null;

        return todo.Subtasks
            .OrderBy(subtask => subtask.SortOrder)
            .ThenBy(subtask => subtask.Id)
            .Select(ToDto)
            .ToList();
    }

    public async Task<(SubtaskResult Result, TodoSubtaskDTO? Subtask)> AddSubtaskAsync(
        int todoId,
        CreateSubtaskRequest request,
        int userId)
    {
        var todo = await GetAccessibleTodoAsync(todoId, userId);
        if (todo is null)
            return (SubtaskResult.NotFound, null);

        var title = request.Title?.Trim() ?? string.Empty;
        if (!TodoInputValidator.TryNormalizeDescription(request.Description, out var description) ||
            title.Length == 0 || title.Length > SubtaskTitleLimit)
        {
            return (SubtaskResult.InvalidInput, null);
        }

        var sortOrder = request.SortOrder ??
            (todo.Subtasks.Count == 0 ? 0 : todo.Subtasks.Max(subtask => subtask.SortOrder) + 1);

        var subtask = new TodoSubtask
        {
            TodoId = todo.Id,
            Title = title,
            Description = description,
            IsCompleted = false,
            SortOrder = sortOrder
        };

        db.TodoSubtasks.Add(subtask);
        todo.IsComplete = false;
        await db.SaveChangesAsync();

        return (SubtaskResult.Success, ToDto(subtask));
    }

    public async Task<SubtaskResult> UpdateSubtaskAsync(
        int todoId,
        int subtaskId,
        UpdateSubtaskRequest request,
        int userId)
    {
        var todo = await GetAccessibleTodoAsync(todoId, userId);
        if (todo is null)
            return SubtaskResult.NotFound;

        var subtask = todo.Subtasks.FirstOrDefault(item => item.Id == subtaskId);
        if (subtask is null)
            return SubtaskResult.NotFound;

        var wouldCompleteParent = todo.Subtasks.All(existing =>
            existing.Id == subtaskId
        ? request.IsCompleted ?? existing.IsCompleted
        : existing.IsCompleted);

        if (IsBlockedCompletion(todo, wouldCompleteParent))
        {
            return SubtaskResult.InvalidInput;
        }

        string? title = null;
        if (request.Title is not null)
        {
            title = request.Title.Trim();
            if (title.Length == 0 || title.Length > SubtaskTitleLimit)
                return SubtaskResult.InvalidInput;
        }

        if (!TodoInputValidator.TryNormalizeDescription(request.Description, out var description))
            return SubtaskResult.InvalidInput;

        if (title is not null)
            subtask.Title = title;

        if (request.ClearDescription)
            subtask.Description = null;
        else if (request.Description is not null)
            subtask.Description = description;

        if (request.IsCompleted is bool isCompleted)
            subtask.IsCompleted = isCompleted;

        if (request.SortOrder is int sortOrder)
            subtask.SortOrder = sortOrder;

        await SyncParentTodoCompletionAsync(todo);
        await db.SaveChangesAsync();
        return SubtaskResult.Success;
    }

    public async Task<SubtaskResult> DeleteSubtaskAsync(int todoId, int subtaskId, int userId)
    {
        var todo = await GetAccessibleTodoAsync(todoId, userId);
        if (todo is null)
            return SubtaskResult.NotFound;

        var subtask = todo.Subtasks.FirstOrDefault(item => item.Id == subtaskId);
        if (subtask is null)
            return SubtaskResult.NotFound;

        var wouldCompleteParent = todo.Subtasks.Count > 1 &&
            todo.Subtasks
                .Where(other => other.Id != subtaskId)
                .All(other => other.IsCompleted);
        if (IsBlockedCompletion(todo, wouldCompleteParent))
        {
            return SubtaskResult.InvalidInput;
        }

        var attachments = subtask.Attachments.ToList();
        todo.Subtasks.Remove(subtask);
        db.TodoSubtasks.Remove(subtask);
        await SyncParentTodoCompletionAsync(todo);
        await db.SaveChangesAsync();
        await AttachmentFileCleanup.DeleteBestEffortAsync(attachments, attachmentStorage, logger);
        return SubtaskResult.Success;
    }

    private bool IsBlockedCompletion(Todo todo, bool wouldCompleteParent)
    {
        if (todo.IsComplete || !wouldCompleteParent)
            return false;

        if (todo.ArchivedAtUtc is not null)
            return true;

        var today = DateOnly.FromDateTime(timeProvider.GetLocalNow().DateTime);
        return TodoInputValidator.IsScheduledInFuture(
            todo.RecurrenceOccurrence?.ScheduledDate ?? todo.StartDate,
            today);
    }

    private Task<Todo?> GetAccessibleTodoAsync(int todoId, int userId) =>
        db.AccessibleTodos(userId)
            .Include(todo => todo.TodoGroup)
            .Include(todo => todo.Subtasks)
                .ThenInclude(subtask => subtask.Attachments)
            .Include(todo => todo.RecurrenceOccurrence)
                .ThenInclude(occurrence => occurrence!.RecurringSeries)
            .AsSplitQuery()
            .FirstOrDefaultAsync(todo => todo.Id == todoId);

    private async Task SyncParentTodoCompletionAsync(Todo todo)
    {
        if (todo.Subtasks.Count == 0)
            return;

        var wasCompleteBeforeTransition = todo.IsComplete;
        todo.IsComplete = todo.Subtasks.All(subtask => subtask.IsCompleted);

        await todoCompletionService.HandleCompletionTransitionAsync(todo, wasCompleteBeforeTransition);
    }

    private static TodoSubtaskDTO ToDto(TodoSubtask subtask) =>
        new(subtask.Id, subtask.Title, subtask.IsCompleted, subtask.SortOrder, subtask.Description);
}
