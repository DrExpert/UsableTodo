using System.Security.Claims;
using TodoApi.Services.Todos.History;

namespace TodoApi.Endpoints;

public static class TaskStatsEndpoints
{
    public static IEndpointRouteBuilder MapTaskStatsEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var stats = endpoints.MapGroup("/taskstats").RequireAuthorization();
        stats.MapGet("/yearly", GetYearlyStats);
        return endpoints;
    }

    private static async Task<IResult> GetYearlyStats(
        int year,
        int? todoGroupId,
        ClaimsPrincipal user,
        ITaskStatsService statsService,
        CancellationToken cancellationToken)
    {
        if (!EndpointUser.TryGetUserId(user, out var userId))
            return ApiProblemResults.Unauthorized();

        if (year is < 1 or > 9999)
            return ApiProblemResults.BadRequest("Year is out of range.");

        return TypedResults.Ok(await statsService.GetYearlyStatsAsync(
            userId,
            year,
            todoGroupId,
            cancellationToken));
    }
}
