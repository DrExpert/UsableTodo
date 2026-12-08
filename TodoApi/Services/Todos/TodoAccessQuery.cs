using TodoApi.Data;
using TodoApi.Models.TodoGroups;
using TodoApi.Models.Todos;

namespace TodoApi.Services.Todos;

internal static class TodoAccessQuery
{
    internal static IQueryable<Todo> AccessibleTodos(this TodoDb db, int userId) =>
        db.Todos.Where(todo =>
            todo.UserId == userId ||
            (todo.TodoGroupId != null &&
             todo.TodoGroup!.Members.Any(member => member.UserId == userId)));
    internal static IQueryable<Todo> AccessibleNonArchivedTodos(this TodoDb db, int userId) =>
        db.AccessibleTodos(userId)
            .Where(todo => todo.ArchivedAtUtc == null);
}
