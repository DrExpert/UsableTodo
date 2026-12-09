using System.Security.Claims;
using TodoApi.DTOs;
using TodoApi.Models.Auth;
using TodoApi.Services.Auth;

namespace TodoApi.Endpoints;

public static class InvitationEndpoints
{
    public static IEndpointRouteBuilder MapInvitationEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var invitations = endpoints.MapGroup("/admin/invitations")
            .RequireAuthorization("AdminOnly");

        invitations.MapGet("/", GetInvitations);
        invitations.MapPost("/", CreateInvitation);
        invitations.MapDelete("/{id:int}", RevokeInvitation);
        return endpoints;
    }

    private static async Task<IResult> GetInvitations(
        HttpContext context,
        IInvitationService invitationService)
    {
        context.Response.Headers.CacheControl = "no-store";
        return TypedResults.Ok(await invitationService.GetRecentAsync());
    }

    private static async Task<IResult> CreateInvitation(
        CreateInvitationRequest request,
        ClaimsPrincipal user,
        HttpContext context,
        IInvitationService invitationService)
    {
        context.Response.Headers.CacheControl = "no-store";
        var userIdValue = user.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(userIdValue, out var adminUserId))
            return ApiProblemResults.Unauthorized();

        var result = await invitationService.CreateAsync(adminUserId, request);
        if (result.Invitation is null)
            return ApiProblemResults.BadRequest(result.Error ?? "Invalid invitation request.");

        return TypedResults.Created(
            $"/admin/invitations/{result.Invitation.Id}",
            result.Invitation);
    }

    private static async Task<IResult> RevokeInvitation(
        int id,
        HttpContext context,
        IInvitationService invitationService)
    {
        context.Response.Headers.CacheControl = "no-store";
        return await invitationService.RevokeAsync(id)
            ? TypedResults.NoContent()
            : ApiProblemResults.NotFound();
    }
}
