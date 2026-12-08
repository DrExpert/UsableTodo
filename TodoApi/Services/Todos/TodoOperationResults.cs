using TodoApi.DTOs;

namespace TodoApi.Services.Todos;

public enum UpdateResult
{
    Success,
    NotFound,
    InvalidInput
}

public enum TodoArchiveResult
{
    Success,
    NotFound,
    Forbidden
}

public sealed record CreateTodoResult(TodoItemDTO? Item, string? Error)
{
    public static CreateTodoResult Success(TodoItemDTO item) => new(item, null);
    public static CreateTodoResult Invalid(string error) => new(null, error);
}
