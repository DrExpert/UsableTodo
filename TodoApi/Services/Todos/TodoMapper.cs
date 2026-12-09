using System.Linq.Expressions;
using TodoApi.DTOs;
using TodoApi.Models.Todos;
using TodoApi.Models.Todos.Recurrence;

namespace TodoApi.Services.Todos;

internal static class TodoMapper
{
    internal static readonly Expression<Func<Todo, TodoItemDTO>> ToDtoExpression = todo =>
        new TodoItemDTO(
            todo.Id,
            todo.Name,
            todo.IsComplete,
            todo.TodoGroupId,
            todo.StartDate,
            todo.DueDate,
            todo.Subtasks.Count(subtask => subtask.IsCompleted),
            todo.Subtasks.Count,
            todo.RecurrenceOccurrence == null || !todo.RecurrenceOccurrence.RecurringSeries.IsActive
                ? RecurrenceType.None
                : todo.RecurrenceOccurrence.RecurringSeries.RecurrenceType,
            todo.RecurrenceOccurrence == null || !todo.RecurrenceOccurrence.RecurringSeries.IsActive
                ? (RecurrenceAnchorMode?)null
                : todo.RecurrenceOccurrence.RecurringSeries.AnchorMode,
            todo.RecurrenceOccurrence == null || !todo.RecurrenceOccurrence.RecurringSeries.IsActive
                ? (OverdueBehavior?)null
                : todo.RecurrenceOccurrence.RecurringSeries.OverdueBehavior,
            todo.RecurrenceOccurrence == null || !todo.RecurrenceOccurrence.RecurringSeries.IsActive
                ? (int?)null
                : todo.RecurrenceOccurrence.RecurringSeries.RecurrenceInterval,
            todo.RecurrenceOccurrence == null || !todo.RecurrenceOccurrence.RecurringSeries.IsActive
                ? (int?)null
                : todo.RecurrenceOccurrence.RecurringSeries.RecurrenceDayOfMonth,
            todo.RecurrenceOccurrence == null || !todo.RecurrenceOccurrence.RecurringSeries.IsActive
                ? (DateOnly?)null
                : todo.RecurrenceOccurrence.RecurringSeries.EndDate,
            todo.Description,
            todo.RecurrenceOccurrence == null ? (DateOnly?)null : todo.RecurrenceOccurrence.ScheduledDate);

    private static readonly Func<Todo, TodoItemDTO> ToDto = ToDtoExpression.Compile();

    internal static TodoItemDTO Map(Todo todo) => ToDto(todo);
}
