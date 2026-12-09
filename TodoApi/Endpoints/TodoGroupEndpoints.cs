using System.Security.Claims;
using TodoApi.DTOs;
using TodoApi.Models.Auth;
using TodoApi.Services.TodoGroups;

namespace TodoApi.Endpoints;

public static class TodoGroupEndpoints
{
    public static IEndpointRouteBuilder MapTodoGroupEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var groups = endpoints.MapGroup("/todogroups").RequireAuthorization();
        groups.MapGet("/", GetUserGroups);
        groups.MapGet("/{id:int}", GetGroupDetails);
        groups.MapPost("/", CreateGroup);
        groups.MapPost("/{id:int}/members", AddGroupMember);
        return endpoints;
    }

    private static async Task<IResult> GetUserGroups(
        ClaimsPrincipal user,
        ITodoGroupService groupService)
    {
        if (!EndpointUser.TryGetUserId(user, out var userId))
            return ApiProblemResults.Unauthorized();

        return TypedResults.Ok(await groupService.GetUserGroupsAsync(userId));
    }

    private static async Task<IResult> GetGroupDetails(
        int id,
        ClaimsPrincipal user,
        ITodoGroupService groupService)
    {
        if (!EndpointUser.TryGetUserId(user, out var userId))
            return ApiProblemResults.Unauthorized();

        var group = await groupService.GetUserGroupDetailsAsync(id, userId);
        return group is not null
            ? TypedResults.Ok(group)
            : ApiProblemResults.NotFound();
    }

    private static async Task<IResult> CreateGroup(
        CreateTodoGroupRequest request,
        ClaimsPrincipal user,
        ITodoGroupService groupService)
    {
        if (!EndpointUser.TryGetUserId(user, out var userId))
            return ApiProblemResults.Unauthorized();

        var result = await groupService.CreateGroupAsync(request, userId);
        if (result.Error is not null || result.Group is null)
            return ApiProblemResults.BadRequest(result.Error ?? "Invalid group data.");

        return TypedResults.Created($"/todogroups/{result.Group.Id}", result.Group);
    }

    private static async Task<IResult> AddGroupMember(
        int id,
        AddGroupMemberRequest request,
        ClaimsPrincipal user,
        ITodoGroupService groupService)
    {
        if (!EndpointUser.TryGetUserId(user, out var userId))
            return ApiProblemResults.Unauthorized();

        var result = await groupService.AddMemberAsync(id, request, userId);
        return result switch
        {
            AddMemberResult.Success => TypedResults.NoContent(),
            AddMemberResult.GroupNotFound => ApiProblemResults.NotFound(),
            AddMemberResult.Forbidden => ApiProblemResults.Forbidden(),
            AddMemberResult.UserNotFound => ApiProblemResults.NotFound("User not found."),
            AddMemberResult.AlreadyMember => ApiProblemResults.Conflict("User is already a member."),
            _ => ApiProblemResults.BadRequest("Unexpected result.")
        };
    }
}
