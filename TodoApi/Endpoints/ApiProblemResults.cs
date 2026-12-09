namespace TodoApi.Endpoints;

/// <summary>
/// Produces consistent RFC 9457 Problem Details error responses across all API endpoints.
/// </summary>
public static class ApiProblemResults
{
    public static IResult BadRequest(string detail) =>
        TypedResults.Problem(
            detail: detail,
            statusCode: StatusCodes.Status400BadRequest,
            title: "Bad Request");

    public static IResult Unauthorized(string? detail = null) =>
        TypedResults.Problem(
            detail: detail ?? "Authentication is required to access this resource.",
            statusCode: StatusCodes.Status401Unauthorized,
            title: "Unauthorized");

    public static IResult Forbidden(string? detail = null) =>
        TypedResults.Problem(
            detail: detail ?? "You do not have permission to perform this action.",
            statusCode: StatusCodes.Status403Forbidden,
            title: "Forbidden");

    public static IResult NotFound(string? detail = null) =>
        TypedResults.Problem(
            detail: detail ?? "The requested resource was not found.",
            statusCode: StatusCodes.Status404NotFound,
            title: "Not Found");

    public static IResult Conflict(string detail) =>
        TypedResults.Problem(
            detail: detail,
            statusCode: StatusCodes.Status409Conflict,
            title: "Conflict");
}
