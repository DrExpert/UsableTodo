using Microsoft.EntityFrameworkCore;
using TodoApi.Data;
using TodoApi.DTOs;
using TodoApi.Services.RecurringTasks;
using TodoApi.Models.Todos;
using TodoApi.Models.Todos.Recurrence;
using TodoApi.Services.Todos;

namespace TodoApi.Services.Todos.Queries;

public sealed class TodoQueryService(TodoDb db, TimeProvider timeProvider) : ITodoQueryService
{
private const int OpenTodoScanBatchSize = 100;

private enum OpenTodoList
{
    ActiveAndScheduled,
    Active,
    Overdue
}

private readonly TodoDb _db = db;
private readonly TimeProvider _timeProvider = timeProvider;
public Task<TodoPageDTO> GetActiveAndScheduledTodosAsync(int userId, int? afterId, int pageSize) =>
    GetOpenTodoPageAsync(userId, afterId, pageSize, OpenTodoList.ActiveAndScheduled);

public async Task<IReadOnlyList<ScheduledOccurrencePreviewDTO>> GetScheduledOccurrencePreviewsAsync(int userId)
{
    var today = DateOnly.FromDateTime(_timeProvider.GetLocalNow().DateTime);
    var accessibleDefinitions = await _db.AccessibleNonArchivedTodos(userId)
        .Select(todo => todo.TaskDefinitionKey)
        .Distinct()
        .ToListAsync();
    if (accessibleDefinitions.Count == 0)
        return [];

    var series = await _db.RecurringSeries
        .Where(item => item.IsActive &&
            item.AnchorMode == RecurrenceAnchorMode.FromSchedule &&
            item.NextScheduledDate > today &&
            (item.EndDate == null || item.NextScheduledDate <= item.EndDate) &&
            accessibleDefinitions.Contains(item.TaskDefinitionKey))
        .Include(item => item.Occurrences)
        .ToListAsync();

    var templates = await _db.AccessibleNonArchivedTodos(userId)
        .Where(todo => accessibleDefinitions.Contains(todo.TaskDefinitionKey))
        .Include(todo => todo.RecurrenceOccurrence)
        .AsNoTracking()
        .ToListAsync();

    return series
        .Where(item => !item.Occurrences.Any(occurrence =>
            occurrence.Status == RecurrenceOccurrenceStatus.Pending &&
            occurrence.ScheduledDate == item.NextScheduledDate))
        .Select(item =>
        {
            var template = templates.FirstOrDefault(todo => todo.TaskDefinitionKey == item.TaskDefinitionKey);
            return template is null ? null : new ScheduledOccurrencePreviewDTO(
                item.Id, template.Name, template.Description, template.TodoGroupId,
                item.NextScheduledDate,
                template.DueDate is DateOnly due && template.StartDate is DateOnly start
                    ? due.AddDays(item.NextScheduledDate.DayNumber - start.DayNumber)
                    : null,
                item.RecurrenceType);
        })
        .Where(preview => preview is not null)
        .Select(preview => preview!)
        .OrderBy(preview => preview.ScheduledDate)
        .ToList();
}

public Task<TodoPageDTO> GetAllCompletedTodosAsync(int userId, int? afterId, int pageSize)
{
    var query = _db.AccessibleNonArchivedTodos(userId)
        .Where(todo => todo.IsComplete);

    return GetPageAsync(query, afterId, pageSize);
}
public Task<TodoPageDTO> GetActiveTodosAsync(int userId, int? afterId, int pageSize) =>
    GetOpenTodoPageAsync(userId, afterId, pageSize, OpenTodoList.Active);

public Task<TodoPageDTO> GetOverdueTodosAsync(int userId, int? afterId, int pageSize) =>
    GetOpenTodoPageAsync(userId, afterId, pageSize, OpenTodoList.Overdue);

public Task<TodoPageDTO> GetArchivedTodosAsync(
    int userId,
    int? afterId,
    int pageSize)
{
    var query = _db.AccessibleTodos(userId)
        .Where(todo => todo.ArchivedAtUtc != null);

    return GetPageAsync(query, afterId, pageSize);
}

private async Task<TodoPageDTO> GetOpenTodoPageAsync(
    int userId,
    int? afterId,
    int pageSize,
    OpenTodoList list)
{
    var boundedPageSize = Math.Clamp(pageSize, 1, 500);
    var today = DateOnly.FromDateTime(_timeProvider.GetLocalNow().DateTime);
    var items = new List<TodoItemDTO>(boundedPageSize + 1);
    var lastScannedId = afterId ?? 0;

    while (items.Count < boundedPageSize + 1)
    {
        var candidates = await _db.AccessibleNonArchivedTodos(userId)
            .Where(todo =>
                todo.Id > lastScannedId &&
                !todo.IsComplete &&
                (todo.RecurrenceOccurrence == null ||
                 todo.RecurrenceOccurrence.Status == RecurrenceOccurrenceStatus.Pending))
            .OrderBy(todo => todo.Id)
            .Include(todo => todo.RecurrenceOccurrence)
                .ThenInclude(occurrence => occurrence!.RecurringSeries)
            .Include(todo => todo.Subtasks)
            .AsSplitQuery()
            .AsNoTracking()
            .Take(OpenTodoScanBatchSize)
            .ToListAsync();

        if (candidates.Count == 0)
            break;

        foreach (var todo in candidates)
        {
            lastScannedId = todo.Id;
            var isOverdue = IsOverdue(todo, today);
            var include = list switch
            {
                OpenTodoList.ActiveAndScheduled => !isOverdue,
                OpenTodoList.Active => !isOverdue && HasStarted(todo, today),
                OpenTodoList.Overdue => isOverdue,
                _ => false
            };

            if (include)
                items.Add(TodoMapper.Map(todo));

            if (items.Count == boundedPageSize + 1)
                break;
        }

        if (candidates.Count < OpenTodoScanBatchSize)
            break;
    }

    var hasMore = items.Count > boundedPageSize;
    if (hasMore)
        items.RemoveAt(items.Count - 1);

    return new TodoPageDTO(items, hasMore ? items[^1].Id : null);
}

private static bool IsOverdue(Todo todo, DateOnly today)
{
    if (todo.RecurrenceOccurrence is not { } occurrence)
        return todo.DueDate is DateOnly dueDate && dueDate < today;

    var series = occurrence.RecurringSeries;
    return RecurrenceDeadlinePolicy.TryGetDeadline(
               occurrence.ScheduledDate,
               todo.DueDate,
               series.RecurrenceType,
               series.RecurrenceInterval,
               series.RecurrenceDayOfMonth,
               out var deadline) &&
           deadline.EffectiveDueDate < today;
}

private static bool HasStarted(Todo todo, DateOnly today) =>
    todo.RecurrenceOccurrence is { } occurrence
        ? occurrence.ScheduledDate <= today
        : todo.StartDate is null || todo.StartDate <= today;

private async Task<TodoPageDTO> GetPageAsync(
    IQueryable<Todo> query,
    int? afterId,
    int pageSize)
{
    var boundedPageSize = Math.Clamp(pageSize, 1, 500);
    if (afterId is int cursor)
        query = query.Where(todo => todo.Id > cursor);

    var rows = await query
        .OrderBy(todo => todo.Id)
        .Select(TodoMapper.ToDtoExpression)
        .Take(boundedPageSize + 1)
        .ToListAsync();

    var hasMore = rows.Count > boundedPageSize;
    if (hasMore)
        rows.RemoveAt(rows.Count - 1);

    return new TodoPageDTO(
        rows,
        hasMore ? rows[^1].Id : null);
}

public async Task<TodoItemDTO?> GetTodoAsync(int id, int userId)
{
    return await _db.AccessibleTodos(userId)
        .Where(t => t.Id == id)
        .Select(TodoMapper.ToDtoExpression)
        .FirstOrDefaultAsync();
}
}
