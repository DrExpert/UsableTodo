using System.Security.Claims;
using TodoApi.DTOs;
using TodoApi.Services.Todos;
using TodoApi.Services.Todos.Archive;
using TodoApi.Services.Todos.Commands;
using TodoApi.Services.Todos.Queries;
using TodoApi.Services.Todos.History;

namespace TodoApi.Endpoints;

public static class TodoEndpoints
{
    private const int DefaultPageSize = 100;

    public static IEndpointRouteBuilder MapTodoEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var todos = endpoints.MapGroup("/todoitems");
        todos.MapGet("/{id:int}", GetTodo);
        todos.MapGet("/", GetActiveAndScheduledTodos);
        todos.MapGet("/complete", GetCompleteTodos);
        todos.MapGet("/active", GetActiveTodos);
        todos.MapGet("/overdue", GetOverdueTodos);
        todos.MapGet("/archived", GetArchivedTodos);
        todos.MapGet("/scheduled-occurrences", GetScheduledOccurrencePreviews);
        todos.MapGet("/{id:int}/history", GetTaskHistory);
        todos.MapPost("/", PostTodo);
        todos.MapPut("/{id:int}", PutTodo);
        todos.MapPatch("/{id:int}", PatchTodo);
        todos.MapDelete("/{id:int}", ArchiveTodo);
        todos.MapPost("/{id:int}/restore", RestoreTodo);
        return endpoints;
    }

    private static async Task<IResult> GetScheduledOccurrencePreviews(
        ClaimsPrincipal user,
        ITodoQueryService todoService)
    {
        if (!EndpointUser.TryGetUserId(user, out var userId))
            return ApiProblemResults.Unauthorized();

        return TypedResults.Ok(await todoService.GetScheduledOccurrencePreviewsAsync(userId));
    }

    private static Task<IResult> GetActiveAndScheduledTodos(
        ClaimsPrincipal user,
        ITodoQueryService todoService,
        int? afterId,
        int? limit) =>
        GetTodoPageAsync(user, afterId, limit, todoService.GetActiveAndScheduledTodosAsync);

    private static Task<IResult> GetActiveTodos(
        ClaimsPrincipal user,
        ITodoQueryService todoService,
        int? afterId,
        int? limit) =>
        GetTodoPageAsync(user, afterId, limit, todoService.GetActiveTodosAsync);

    private static Task<IResult> GetOverdueTodos(
        ClaimsPrincipal user,
        ITodoQueryService todoService,
        int? afterId,
        int? limit) =>
        GetTodoPageAsync(user, afterId, limit, todoService.GetOverdueTodosAsync);

    private static Task<IResult> GetArchivedTodos(
        ClaimsPrincipal user,
        ITodoQueryService todoService,
        int? afterId,
        int? limit) =>
        GetTodoPageAsync(user, afterId, limit, todoService.GetArchivedTodosAsync);

    private static Task<IResult> GetCompleteTodos(
        ClaimsPrincipal user,
        ITodoQueryService todoService,
        int? afterId,
        int? limit) =>
        GetTodoPageAsync(user, afterId, limit, todoService.GetAllCompletedTodosAsync);

    private static async Task<IResult> GetTodoPageAsync(
        ClaimsPrincipal user,
        int? afterId,
        int? limit,
        Func<int, int?, int, Task<TodoPageDTO>> getPage)
    {
        if (!EndpointUser.TryGetUserId(user, out var userId))
            return ApiProblemResults.Unauthorized();

        if (afterId is < 0 || limit is < 1)
            return ApiProblemResults.BadRequest("Invalid pagination parameters.");

        var page = await getPage(userId, afterId, limit ?? DefaultPageSize);
        return TypedResults.Ok(page);
    }

    private static async Task<IResult> GetTodo(ClaimsPrincipal user, int id, ITodoQueryService todoService)
    {
        if (!EndpointUser.TryGetUserId(user, out var userId))
            return ApiProblemResults.Unauthorized();

        var item = await todoService.GetTodoAsync(id, userId);
        return item is TodoItemDTO todo
            ? TypedResults.Ok(todo)
            : ApiProblemResults.NotFound();
    }

    private static async Task<IResult> GetTaskHistory(
        ClaimsPrincipal user,
        int id,
        ITaskOutcomeService outcomeService,
        CancellationToken cancellationToken)
    {
        if (!EndpointUser.TryGetUserId(user, out var userId))
            return ApiProblemResults.Unauthorized();

        var history = await outcomeService.GetTaskHistoryAsync(id, userId, cancellationToken);
        return history is null
            ? ApiProblemResults.NotFound()
            : TypedResults.Ok(history);
    }

    private static async Task<IResult> PostTodo(
        ClaimsPrincipal user,
        CreateTodoRequest todo,
        ITodoCommandService todoService)
    {
        if (!EndpointUser.TryGetUserId(user, out var userId))
            return ApiProblemResults.Unauthorized();

        var result = await todoService.CreateTodoAsync(todo, userId);
        if (result.Error is not null || result.Item is null)
            return ApiProblemResults.BadRequest(result.Error ?? "Invalid data");

        return TypedResults.Created($"/todoitems/{result.Item.Id}", result.Item);
    }

    private static async Task<IResult> PutTodo(
        ClaimsPrincipal user,
        int id,
        ReplaceTodoRequest inputTodo,
        ITodoCommandService todoService)
    {
        if (!EndpointUser.TryGetUserId(user, out var userId))
            return ApiProblemResults.Unauthorized();

        var result = await todoService.PutTodoAsync(id, inputTodo, userId);
        return MapUpdateResult(result);
    }

    private static async Task<IResult> PatchTodo(
        ClaimsPrincipal user,
        int id,
        TodoPatchDTO inputTodo,
        ITodoCommandService todoService)
    {
        if (!EndpointUser.TryGetUserId(user, out var userId))
            return ApiProblemResults.Unauthorized();

        var result = await todoService.PatchTodoAsync(id, inputTodo, userId);
        return MapUpdateResult(result);
    }

    private static async Task<IResult> ArchiveTodo(
    ClaimsPrincipal user,
    int id,
    ITodoArchiveService todoService,
    CancellationToken cancellationToken)
    {
        if (!EndpointUser.TryGetUserId(user, out var userId))
            return ApiProblemResults.Unauthorized();

        var result = await todoService.ArchiveTodoAsync(
            id,
            userId,
            cancellationToken);

        return MapArchiveResult(result);
    }

    private static async Task<IResult> RestoreTodo(
        ClaimsPrincipal user,
        int id,
        ITodoArchiveService todoService,
        CancellationToken cancellationToken)
    {
        if (!EndpointUser.TryGetUserId(user, out var userId))
            return ApiProblemResults.Unauthorized();

        var result = await todoService.RestoreTodoAsync(
            id,
            userId,
            cancellationToken);

        return MapArchiveResult(result);
    }

    private static IResult MapUpdateResult(UpdateResult result) => result switch
    {
        UpdateResult.InvalidInput => ApiProblemResults.BadRequest("Invalid input data"),
        UpdateResult.NotFound => ApiProblemResults.NotFound(),
        UpdateResult.Success => TypedResults.NoContent(),
        _ => ApiProblemResults.BadRequest("Unexpected update result")
    };

    private static IResult MapArchiveResult(TodoArchiveResult result) => result switch
    {
        TodoArchiveResult.Success => TypedResults.NoContent(),
        TodoArchiveResult.NotFound => ApiProblemResults.NotFound(),
        TodoArchiveResult.Forbidden => ApiProblemResults.Forbidden(),
        _ => ApiProblemResults.BadRequest("Unexpected archive result.")
    };
}
