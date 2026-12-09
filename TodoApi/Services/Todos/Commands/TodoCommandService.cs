using Microsoft.EntityFrameworkCore;
using TodoApi.Data;
using TodoApi.DTOs;
using TodoApi.Services.Todos;
using TodoApi.Models.Auth;
using TodoApi.Models.TodoGroups;
using TodoApi.Models.Todos;
using TodoApi.Models.Todos.Recurrence;
using TodoApi.Services.Todos.Completion;
using TodoApi.Services.Todos.Recurrence;

namespace TodoApi.Services.Todos.Commands;

public sealed class TodoCommandService(
    TodoDb db,
    ITodoCompletionService todoCompletionService,
    ITodoRecurrenceService todoRecurrenceService,
    TimeProvider timeProvider) : ITodoCommandService
{
    private readonly TodoDb _db = db;
    private readonly ITodoCompletionService _todoCompletionService = todoCompletionService;
    private readonly ITodoRecurrenceService _todoRecurrenceService = todoRecurrenceService;
    private readonly TimeProvider _timeProvider = timeProvider;
    private Task<bool> IsMemberOfGroupAsync(int groupId, int userId) =>
        _db.TodoGroupMembers.AnyAsync(member =>
            member.TodoGroupId == groupId &&
            member.UserId == userId);

    private DateOnly Today() => DateOnly.FromDateTime(_timeProvider.GetLocalNow().DateTime);

    private async Task<bool> HasIncompleteSubtasksAsync(int todoId) =>
        await _db.TodoSubtasks.AnyAsync(s => s.TodoId == todoId && !s.IsCompleted);

    public async Task<CreateTodoResult> CreateTodoAsync(CreateTodoRequest todo, int userId)
    {
        if (!TodoInputValidator.IsValidDateRange(todo.StartDate, todo.DueDate))
            return CreateTodoResult.Invalid("Invalid dates, task cannot start after it ends.");

        if (!_todoRecurrenceService.ValidateConfig(
            todo.RecurrenceType,
            todo.RecurrenceInterval,
            todo.RecurrenceDayOfMonth,
            todo.RecurrenceAnchorMode,
            todo.OverdueBehavior))
            return CreateTodoResult.Invalid("Invalid recurrence configuration.");

        if (todo.RecurrenceType != RecurrenceType.None)
        {
            var firstScheduledDate = todo.StartDate ??
                DateOnly.FromDateTime(_timeProvider.GetLocalNow().DateTime);

            if (!_todoRecurrenceService.ValidateOccurrenceDeadline(
                firstScheduledDate,
                todo.DueDate,
                todo.RecurrenceType,
                todo.RecurrenceInterval,
                todo.RecurrenceDayOfMonth))
            {
                return CreateTodoResult.Invalid(
                    "Due date must be on or after the first occurrence and before the next recurrence slot.");
            }
        }

        if (todo.RecurrenceType != RecurrenceType.None && todo.IsComplete)
            return CreateTodoResult.Invalid("A recurring todo must be created incomplete.");

        if (todo.IsComplete && TodoInputValidator.IsScheduledInFuture(todo.StartDate, Today()))
            return CreateTodoResult.Invalid("Cannot complete a task before its start date.");

        if (!TodoInputValidator.TryNormalizeName(todo.Name, out var trimmed))
            return CreateTodoResult.Invalid("Name must be 1-200 characters long.");
        if (!TodoInputValidator.TryNormalizeDescription(todo.Description, out var description))
            return CreateTodoResult.Invalid("Description exceeds character limit");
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
            DueDate = todo.DueDate,
            Description = description
        };

        if (todo.TodoGroupId is int todoGroupId)
        {
            todoItem.TodoGroup = await _db.TodoGroups
                .FirstAsync(group => group.Id == todoGroupId);
        }

        _db.Todos.Add(todoItem);

        await _todoRecurrenceService.ApplyConfigAsync(
            todoItem,
            todo.RecurrenceType,
            todo.RecurrenceAnchorMode,
            todo.OverdueBehavior,
            todo.RecurrenceInterval,
            todo.RecurrenceDayOfMonth,
            todo.RecurrenceEndDate);

        await using var transaction = await _db.Database.BeginTransactionAsync();
        await _db.SaveChangesAsync();

        if (todoItem.IsComplete)
        {
            await _todoCompletionService.HandleCompletionTransitionAsync(
                todoItem,
                wasCompleteBeforeTransition: false);
            await _db.SaveChangesAsync();
        }

        await transaction.CommitAsync();

        return CreateTodoResult.Success(TodoMapper.Map(todoItem));
    }

    public async Task<UpdateResult> PutTodoAsync(int id, ReplaceTodoRequest inputTodo, int userId)
    {
        if (!TodoInputValidator.IsValidDateRange(inputTodo.StartDate, inputTodo.DueDate))
            return UpdateResult.InvalidInput;

        if (!_todoRecurrenceService.ValidateConfig(
            inputTodo.RecurrenceType,
            inputTodo.RecurrenceInterval,
            inputTodo.RecurrenceDayOfMonth,
            inputTodo.RecurrenceAnchorMode,
            inputTodo.OverdueBehavior))
            return UpdateResult.InvalidInput;

        if (inputTodo.TodoGroupId is int groupId)
        {
            if (!await IsMemberOfGroupAsync(groupId, userId)) return UpdateResult.InvalidInput;
        }

        var todo = await _db.AccessibleTodos(userId)
            .Include(t => t.RecurrenceOccurrence)
                .ThenInclude(o => o!.RecurringSeries)
            .Include(t => t.TodoGroup)
            .Include(t => t.Subtasks)
            .FirstOrDefaultAsync(t => t.Id == id);
        if (todo is null) return UpdateResult.NotFound;

        if (todo.ArchivedAtUtc is not null &&
            !todo.IsComplete &&
            inputTodo.IsComplete)
        {
            return UpdateResult.InvalidInput;
        }

        if (inputTodo.RecurrenceType != RecurrenceType.None)
        {
            var scheduledDate =
                todo.RecurrenceOccurrence?.ScheduledDate
                ?? inputTodo.StartDate
                ?? DateOnly.FromDateTime(_timeProvider.GetLocalNow().DateTime);

            if (!_todoRecurrenceService.ValidateOccurrenceDeadline(
                scheduledDate,
                inputTodo.DueDate,
                inputTodo.RecurrenceType,
                inputTodo.RecurrenceInterval,
                inputTodo.RecurrenceDayOfMonth))
            {
                return UpdateResult.InvalidInput;
            }
        }

        if (!TodoInputValidator.TryNormalizeName(inputTodo.Name, out var trimmed))
            return UpdateResult.InvalidInput;
        if (!TodoInputValidator.TryNormalizeDescription(inputTodo.Description, out var description))
            return UpdateResult.InvalidInput;

        if (inputTodo.IsComplete && await HasIncompleteSubtasksAsync(todo.Id))
            return UpdateResult.InvalidInput;

        if (inputTodo.IsComplete &&
            !todo.IsComplete &&
            TodoInputValidator.IsScheduledInFuture(
                todo.RecurrenceOccurrence?.ScheduledDate ?? inputTodo.StartDate,
                Today()))
        {
            return UpdateResult.InvalidInput;
        }

        var wasCompleteBeforeTransition = todo.IsComplete;

        todo.Name = trimmed;
        todo.IsComplete = inputTodo.IsComplete;
        todo.TodoGroupId = inputTodo.TodoGroupId;
        todo.StartDate = inputTodo.StartDate;
        todo.DueDate = inputTodo.DueDate;
        todo.Description = description;

        await _todoRecurrenceService.ApplyConfigAsync(
            todo,
            inputTodo.RecurrenceType,
            inputTodo.RecurrenceAnchorMode,
            inputTodo.OverdueBehavior,
            inputTodo.RecurrenceInterval,
            inputTodo.RecurrenceDayOfMonth,
            inputTodo.RecurrenceEndDate);

        await _todoCompletionService.HandleCompletionTransitionAsync(todo, wasCompleteBeforeTransition);

        await _db.SaveChangesAsync();

        return UpdateResult.Success;
    }

    public async Task<UpdateResult> PatchTodoAsync(int id, TodoPatchDTO inputTodo, int userId)
    {
        var todo = await _db.AccessibleTodos(userId)
            .Include(t => t.RecurrenceOccurrence)
                .ThenInclude(o => o!.RecurringSeries)
            .Include(t => t.TodoGroup)
            .Include(t => t.Subtasks)
            .FirstOrDefaultAsync(t => t.Id == id);
        if (todo is null) return UpdateResult.NotFound;

        if (todo.ArchivedAtUtc is not null &&
            !todo.IsComplete &&
            inputTodo.IsComplete is true)
        {
            return UpdateResult.InvalidInput;
        }

        string? trimmed = null;

        if (inputTodo.Name is not null)
        {
            if (!TodoInputValidator.TryNormalizeName(inputTodo.Name, out trimmed))
                return UpdateResult.InvalidInput;
        }

        string? normalizedDescription = null;
        if (inputTodo.Description is not null &&
            !TodoInputValidator.TryNormalizeDescription(inputTodo.Description, out normalizedDescription))
            return UpdateResult.InvalidInput;

        if (inputTodo.ClearDates)
        {
            todo.StartDate = null;
            todo.DueDate = null;
        }
        else
        {
            var nextStartDate = inputTodo.StartDate ?? todo.StartDate;
            var nextDueDate = inputTodo.DueDate ?? todo.DueDate;

            if (!TodoInputValidator.IsValidDateRange(nextStartDate, nextDueDate))
                return UpdateResult.InvalidInput;

            todo.StartDate = nextStartDate;
            todo.DueDate = nextDueDate;
        }

        if (inputTodo.IsComplete is true && await HasIncompleteSubtasksAsync(todo.Id))
            return UpdateResult.InvalidInput;

        if (inputTodo.IsComplete is true &&
            !todo.IsComplete &&
            TodoInputValidator.IsScheduledInFuture(
                todo.RecurrenceOccurrence?.ScheduledDate ?? todo.StartDate,
                Today()))
        {
            return UpdateResult.InvalidInput;
        }
        if (inputTodo.ClearRecurrence)
        {
            await _todoRecurrenceService.ApplyConfigAsync(
                todo,
                RecurrenceType.None,
                null,
                null,
                null,
                null,
                null);
        }
        else if (inputTodo.RecurrenceType is RecurrenceType nextType
            || inputTodo.RecurrenceAnchorMode is not null
            || inputTodo.OverdueBehavior is not null
            || inputTodo.RecurrenceInterval is not null
            || inputTodo.RecurrenceDayOfMonth is not null
            || inputTodo.RecurrenceEndDate is not null
            || inputTodo.ClearRecurrenceEndDate)
        {
            var currentSeries = todo.RecurrenceOccurrence?.RecurringSeries;
            var effectiveType = inputTodo.RecurrenceType
                ?? currentSeries?.RecurrenceType
                ?? RecurrenceType.None;
            var effectiveInterval = inputTodo.RecurrenceInterval ?? currentSeries?.RecurrenceInterval;
            var effectiveDayOfMonth = inputTodo.RecurrenceDayOfMonth ?? currentSeries?.RecurrenceDayOfMonth;
            var effectiveAnchor = inputTodo.RecurrenceAnchorMode ?? currentSeries?.AnchorMode;
            var effectiveOverdue = inputTodo.OverdueBehavior ?? currentSeries?.OverdueBehavior;
            var effectiveEndDate = inputTodo.ClearRecurrenceEndDate
                ? null
                : inputTodo.RecurrenceEndDate ?? currentSeries?.EndDate;

            if (!_todoRecurrenceService.ValidateConfig(
                effectiveType,
                effectiveInterval,
                effectiveDayOfMonth,
                effectiveAnchor,
                effectiveOverdue))
                return UpdateResult.InvalidInput;

            await _todoRecurrenceService.ApplyConfigAsync(
                todo,
                effectiveType,
                effectiveAnchor,
                effectiveOverdue,
                effectiveInterval,
                effectiveDayOfMonth,
                effectiveEndDate);
        }

        var recurrenceSeries = todo.RecurrenceOccurrence?.RecurringSeries;

        var resultingRecurrenceType = inputTodo.ClearRecurrence
            ? RecurrenceType.None
            : inputTodo.RecurrenceType
                ?? recurrenceSeries?.RecurrenceType
                ?? RecurrenceType.None;

        var deadlineRelatedChange =
            inputTodo.StartDate is not null ||
            inputTodo.DueDate is not null ||
            inputTodo.ClearDates ||
            inputTodo.RecurrenceType.HasValue ||
            inputTodo.RecurrenceAnchorMode.HasValue ||
            inputTodo.OverdueBehavior.HasValue ||
            inputTodo.RecurrenceInterval.HasValue ||
            inputTodo.RecurrenceDayOfMonth.HasValue ||
            inputTodo.RecurrenceEndDate is not null ||
            inputTodo.ClearRecurrence ||
            inputTodo.ClearRecurrenceEndDate;

        if (deadlineRelatedChange &&
            resultingRecurrenceType != RecurrenceType.None &&
            todo.RecurrenceOccurrence is { } occurrence &&
            recurrenceSeries is not null)
        {
            if (!_todoRecurrenceService.ValidateOccurrenceDeadline(
                occurrence.ScheduledDate,
                todo.DueDate,
                resultingRecurrenceType,
                recurrenceSeries.RecurrenceInterval,
                recurrenceSeries.RecurrenceDayOfMonth))
            {
                return UpdateResult.InvalidInput;
            }
        }

        if (trimmed is not null) todo.Name = trimmed;
        if (inputTodo.ClearDescription)
            todo.Description = null;
        else if (inputTodo.Description is not null)
            todo.Description = normalizedDescription;

        var wasCompleteBeforeTransition = todo.IsComplete;
        if (inputTodo.IsComplete is bool isComplete) todo.IsComplete = isComplete;

        if (inputTodo.TodoGroupId is int groupId)
        {
            if (!await IsMemberOfGroupAsync(groupId, userId)) return UpdateResult.InvalidInput;
            todo.TodoGroupId = groupId;
        }
        if (inputTodo.ClearTodoGroup) todo.TodoGroupId = null;
        await _todoCompletionService.HandleCompletionTransitionAsync(todo, wasCompleteBeforeTransition, inputTodo.CompletedOn);

        await _db.SaveChangesAsync();
        return UpdateResult.Success;
    }
}
