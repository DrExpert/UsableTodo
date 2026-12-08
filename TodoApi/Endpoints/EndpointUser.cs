using System.Security.Claims;

namespace TodoApi.Endpoints;

internal static class EndpointUser
{
    internal static bool TryGetUserId(ClaimsPrincipal user, out int userId)
    {
        var rawId = user.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(rawId, out userId);
    }
}
