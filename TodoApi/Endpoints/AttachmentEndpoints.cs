using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using TodoApi.Services.Attachments;

namespace TodoApi.Endpoints;

public static class AttachmentEndpoints
{
    public static IEndpointRouteBuilder MapAttachmentEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var todoAttachments = endpoints.MapGroup("/todoitems/{todoId:int}/attachments")
            .RequireAuthorization();
        MapRoutes(todoAttachments, hasSubtask: false);

        var subtaskAttachments = endpoints.MapGroup(
                "/todoitems/{todoId:int}/subtasks/{subtaskId:int}/attachments")
            .RequireAuthorization();
        MapRoutes(subtaskAttachments, hasSubtask: true);

        return endpoints;
    }

    private static void MapRoutes(RouteGroupBuilder group, bool hasSubtask)
    {
        if (hasSubtask)
            group.MapGet("/", GetSubtaskAttachments);
        else
            group.MapGet("/", GetTodoAttachments);

        if (hasSubtask)
            group.MapPost("/", AddSubtaskAttachment).DisableAntiforgery();
        else
            group.MapPost("/", AddTodoAttachment).DisableAntiforgery();

        if (hasSubtask)
        {
            group.MapGet("/{attachmentId:int}", OpenSubtaskAttachment);
            group.MapDelete("/{attachmentId:int}", DeleteSubtaskAttachment);
        }
        else
        {
            group.MapGet("/{attachmentId:int}", OpenTodoAttachment);
            group.MapDelete("/{attachmentId:int}", DeleteTodoAttachment);
        }
    }

    private static Task<IResult> GetTodoAttachments(
        int todoId, ClaimsPrincipal user, IAttachmentService service, CancellationToken cancellationToken) =>
        GetList(todoId, null, user, service, cancellationToken);

    private static Task<IResult> GetSubtaskAttachments(
        int todoId, int subtaskId, ClaimsPrincipal user, IAttachmentService service,
        CancellationToken cancellationToken) =>
        GetList(todoId, subtaskId, user, service, cancellationToken);

    private static async Task<IResult> GetList(
        int todoId, int? subtaskId, ClaimsPrincipal user, IAttachmentService service,
        CancellationToken cancellationToken)
    {
        if (!EndpointUser.TryGetUserId(user, out var userId))
            return ApiProblemResults.Unauthorized();

        var attachments = await service.GetForTodoAsync(todoId, subtaskId, userId, cancellationToken);
        return attachments is null ? ApiProblemResults.NotFound() : TypedResults.Ok(attachments);
    }

    private static Task<IResult> AddTodoAttachment(
        int todoId, ClaimsPrincipal user, IAttachmentService service,
        [FromForm] IFormFile? file, CancellationToken cancellationToken) =>
        Add(todoId, null, user, service, file, cancellationToken);

    private static Task<IResult> AddSubtaskAttachment(
        int todoId, int subtaskId, ClaimsPrincipal user, IAttachmentService service,
        [FromForm] IFormFile? file, CancellationToken cancellationToken) =>
        Add(todoId, subtaskId, user, service, file, cancellationToken);

    private static async Task<IResult> Add(
        int todoId, int? subtaskId, ClaimsPrincipal user, IAttachmentService service,
        IFormFile? file, CancellationToken cancellationToken)
    {
        if (!EndpointUser.TryGetUserId(user, out var userId))
            return ApiProblemResults.Unauthorized();

        var (result, attachment) = await service.AddAsync(
            todoId, subtaskId, userId, file, cancellationToken);
        var location = subtaskId is int id
            ? $"/todoitems/{todoId}/subtasks/{id}/attachments/{attachment?.Id}"
            : $"/todoitems/{todoId}/attachments/{attachment?.Id}";
        return result switch
        {
            AttachmentResult.NotFound => ApiProblemResults.NotFound(),
            AttachmentResult.InvalidInput => ApiProblemResults.BadRequest(
                "Provide a PNG, JPEG, or WebP image up to 10 MB."),
            AttachmentResult.Success when attachment is not null => TypedResults.Created(
                location, attachment),
            _ => ApiProblemResults.BadRequest("Unexpected attachment result.")
        };
    }

    private static Task<IResult> OpenTodoAttachment(
        int todoId, int attachmentId, ClaimsPrincipal user, IAttachmentService service,
        CancellationToken cancellationToken) =>
        Open(todoId, null, attachmentId, user, service, cancellationToken);

    private static Task<IResult> OpenSubtaskAttachment(
        int todoId, int subtaskId, int attachmentId, ClaimsPrincipal user,
        IAttachmentService service, CancellationToken cancellationToken) =>
        Open(todoId, subtaskId, attachmentId, user, service, cancellationToken);

    private static async Task<IResult> Open(
        int todoId, int? subtaskId, int attachmentId, ClaimsPrincipal user,
        IAttachmentService service, CancellationToken cancellationToken)
    {
        if (!EndpointUser.TryGetUserId(user, out var userId))
            return ApiProblemResults.Unauthorized();

        var (result, download) = await service.OpenAsync(
            todoId, subtaskId, attachmentId, userId, cancellationToken);
        return result == AttachmentResult.Success && download is not null
            ? TypedResults.File(download.Content, download.ContentType, download.FileName)
            : ApiProblemResults.NotFound();
    }

    private static Task<IResult> DeleteTodoAttachment(
        int todoId, int attachmentId, ClaimsPrincipal user, IAttachmentService service,
        CancellationToken cancellationToken) =>
        Delete(todoId, null, attachmentId, user, service, cancellationToken);

    private static Task<IResult> DeleteSubtaskAttachment(
        int todoId, int subtaskId, int attachmentId, ClaimsPrincipal user,
        IAttachmentService service, CancellationToken cancellationToken) =>
        Delete(todoId, subtaskId, attachmentId, user, service, cancellationToken);

    private static async Task<IResult> Delete(
        int todoId, int? subtaskId, int attachmentId, ClaimsPrincipal user,
        IAttachmentService service, CancellationToken cancellationToken)
    {
        if (!EndpointUser.TryGetUserId(user, out var userId))
            return ApiProblemResults.Unauthorized();

        var result = await service.DeleteAsync(
            todoId, subtaskId, attachmentId, userId, cancellationToken);
        return result switch
        {
            AttachmentResult.Success => TypedResults.NoContent(),
            _ => ApiProblemResults.NotFound()
        };
    }
}
