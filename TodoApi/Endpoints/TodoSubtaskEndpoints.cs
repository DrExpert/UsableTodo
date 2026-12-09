using System.Security.Claims;
using TodoApi.DTOs;
using TodoApi.Services.Todos.Subtasks;

namespace TodoApi.Endpoints;

public static class TodoSubtaskEndpoints
{
    public static IEndpointRouteBuilder MapTodoSubtaskEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var subtasks = endpoints.MapGroup("/todoitems/{todoId:int}/subtasks")
            .RequireAuthorization();
        subtasks.MapGet("/", GetSubtasks);
        subtasks.MapPost("/", AddSubtask);
        subtasks.MapPatch("/{subtaskId:int}", UpdateSubtask);
        subtasks.MapDelete("/{subtaskId:int}", DeleteSubtask);
        return endpoints;
    }

    private static async Task<IResult> GetSubtasks(
        int todoId,
        ClaimsPrincipal user,
        ITodoSubtaskService subtaskService)
    {
        if (!EndpointUser.TryGetUserId(user, out var userId))
            return ApiProblemResults.Unauthorized();

        var subtasks = await subtaskService.GetSubtasksAsync(todoId, userId);
        return subtasks is not null
            ? TypedResults.Ok(subtasks)
            : ApiProblemResults.NotFound();
    }

    private static async Task<IResult> AddSubtask(
        int todoId,
        CreateSubtaskRequest request,
        ClaimsPrincipal user,
        ITodoSubtaskService subtaskService)
    {
        if (!EndpointUser.TryGetUserId(user, out var userId))
            return ApiProblemResults.Unauthorized();

        var (result, created) = await subtaskService.AddSubtaskAsync(todoId, request, userId);
        return result switch
        {
            SubtaskResult.NotFound => ApiProblemResults.NotFound(),
            SubtaskResult.InvalidInput => ApiProblemResults.BadRequest("Invalid subtask data."),
            SubtaskResult.Success when created is not null =>
                TypedResults.Created($"/todoitems/{todoId}/subtasks/{created.Id}", created),
            _ => ApiProblemResults.BadRequest("Unexpected subtask result.")
        };
    }

    private static async Task<IResult> UpdateSubtask(
        int todoId,
        int subtaskId,
        UpdateSubtaskRequest request,
        ClaimsPrincipal user,
        ITodoSubtaskService subtaskService)
    {
        if (!EndpointUser.TryGetUserId(user, out var userId))
            return ApiProblemResults.Unauthorized();

        var result = await subtaskService.UpdateSubtaskAsync(todoId, subtaskId, request, userId);
        return result switch
        {
            SubtaskResult.NotFound => ApiProblemResults.NotFound(),
            SubtaskResult.InvalidInput => ApiProblemResults.BadRequest("Invalid subtask data."),
            SubtaskResult.Success => TypedResults.NoContent(),
            _ => ApiProblemResults.BadRequest("Unexpected subtask result.")
        };
    }

    private static async Task<IResult> DeleteSubtask(
        int todoId,
        int subtaskId,
        ClaimsPrincipal user,
        ITodoSubtaskService subtaskService)
    {
        if (!EndpointUser.TryGetUserId(user, out var userId))
            return ApiProblemResults.Unauthorized();

        var result = await subtaskService.DeleteSubtaskAsync(todoId, subtaskId, userId);

        return result switch
        {
            SubtaskResult.NotFound => ApiProblemResults.NotFound(),
            SubtaskResult.InvalidInput => ApiProblemResults.BadRequest(
                "Restore the task before an operation that would complete it."),
            SubtaskResult.Success => TypedResults.NoContent(),
            _ => ApiProblemResults.BadRequest("Unexpected subtask result.")
        };
    }
}
