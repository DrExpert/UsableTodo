using TodoApi.DTOs;
using TodoApi.Services.Auth;
using Microsoft.AspNetCore.Antiforgery;
using System.Security.Claims;
using TodoApi.Models.Auth;

namespace TodoApi.Endpoints;

public static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var auth = endpoints.MapGroup("/auth").RequireRateLimiting("auth");
        auth.MapGet("/csrf", GetCsrfToken);
        auth.MapGet("/session", GetSession).RequireAuthorization();
        auth.MapPost("/invitations/accept", AcceptInvitation);
        auth.MapPost("/login", Login);
        auth.MapPost("/logout", Logout);
        auth.MapPost("/password", ChangePassword).RequireAuthorization();
        auth.MapPost("/password-reset/request", RequestPasswordReset);
        auth.MapPost("/password-reset/confirm", ConfirmPasswordReset);

        var adminResets = endpoints.MapGroup("/admin/password-resets")
            .RequireAuthorization("AdminOnly");
        adminResets.MapPost("/", CreateAdminPasswordReset);

        return endpoints;
    }

    private static async Task<IResult> AcceptInvitation(
        AcceptInvitationRequest request,
        HttpContext context,
        IInvitationService invitationService)
    {
        context.Response.Headers.CacheControl = "no-store";
        var result = await invitationService.AcceptAsync(request);
        return result.Status == AcceptInvitationStatus.Accepted
            ? TypedResults.NoContent()
            : ApiProblemResults.BadRequest(result.Error ?? "Invalid invitation request.");
    }

    private static async Task<IResult> Login(
        LoginRequest request,
        HttpContext context,
        IAuthService authService)
    {
        var result = await authService.LoginAsync(request);
        if (result.Response is null)
            return ApiProblemResults.Unauthorized("Invalid username or password.");

        SetSessionCookie(context, result.Token);
        return TypedResults.Ok(result.Response);
    }

    private static IResult GetCsrfToken(
        HttpContext context,
        IAntiforgery antiforgery,
        IEmailSender emailSender)
    {
        context.Response.Headers.CacheControl = "no-store";
        var tokens = antiforgery.GetAndStoreTokens(context);
        return TypedResults.Ok(new CsrfTokenResponse(tokens.RequestToken!, emailSender.IsConfigured));
    }

    private static IResult GetSession(ClaimsPrincipal user, HttpContext context)
    {
        context.Response.Headers.CacheControl = "no-store";
        if (!EndpointUser.TryGetUserId(user, out var userId))
            return ApiProblemResults.Unauthorized();

        var username = user.FindFirstValue(ClaimTypes.Name) ?? user.Identity?.Name ?? "";
        var email = user.FindFirstValue(ClaimTypes.Email) ?? "";
        var isAdmin = string.Equals(
            user.FindFirstValue(ClaimTypes.Role),
            UserRole.Admin.ToString(),
            StringComparison.Ordinal);
        return TypedResults.Ok(new AuthResponse(userId, username, email, isAdmin));
    }

    private static async Task<IResult> Logout(
        ClaimsPrincipal user,
        HttpContext context,
        IAuthService authService)
    {
        context.Response.Headers.CacheControl = "no-store";
        if (user.Identity?.IsAuthenticated == true &&
            EndpointUser.TryGetUserId(user, out var userId))
        {
            await authService.RevokeSessionsAsync(userId);
        }

        context.Response.Cookies.Delete(AuthCookie.Name, AuthCookie.CreateOptions());
        return TypedResults.NoContent();
    }

    private static void SetSessionCookie(HttpContext context, string? token)
    {
        context.Response.Headers.CacheControl = "no-store";
        if (!string.IsNullOrEmpty(token))
            context.Response.Cookies.Append(AuthCookie.Name, token, AuthCookie.CreateOptions());
    }

    private static async Task<IResult> ChangePassword(
        ChangePasswordRequest request,
        System.Security.Claims.ClaimsPrincipal user,
        HttpContext context,
        IAuthService authService)
    {
        if (!EndpointUser.TryGetUserId(user, out var userId))
            return ApiProblemResults.Unauthorized();

        var result = await authService.ChangePasswordAsync(userId, request);
        if (result.Status == ChangePasswordStatus.Success)
            context.Response.Cookies.Delete(AuthCookie.Name, AuthCookie.CreateOptions());

        return result.Status switch
        {
            ChangePasswordStatus.Success => TypedResults.NoContent(),
            ChangePasswordStatus.Unauthorized => ApiProblemResults.Unauthorized("Current password is invalid."),
            ChangePasswordStatus.InvalidNewPassword => ApiProblemResults.BadRequest(
                result.Error ?? "Invalid new password."),
            _ => ApiProblemResults.BadRequest("Unexpected password change result.")
        };
    }

    private static async Task<IResult> RequestPasswordReset(
        RequestPasswordResetRequest request,
        HttpContext context,
        IPasswordResetService passwordResetService,
        CancellationToken cancellationToken)
    {
        context.Response.Headers.CacheControl = "no-store";
        var accepted = await passwordResetService.RequestSelfServiceResetAsync(request, cancellationToken);
        return accepted
            ? TypedResults.NoContent()
            : ApiProblemResults.BadRequest("Password reset by email is unavailable because SMTP is not configured.");
    }

    private static async Task<IResult> ConfirmPasswordReset(
        ConfirmPasswordResetRequest request,
        HttpContext context,
        IPasswordResetService passwordResetService,
        CancellationToken cancellationToken)
    {
        context.Response.Headers.CacheControl = "no-store";
        var result = await passwordResetService.ConfirmResetAsync(request, cancellationToken);
        return result.Status == ConfirmPasswordResetStatus.Success
            ? TypedResults.NoContent()
            : ApiProblemResults.BadRequest(result.Error ?? "Invalid or expired password reset token.");
    }

    private static async Task<IResult> CreateAdminPasswordReset(
        AdminCreatePasswordResetRequest request,
        ClaimsPrincipal user,
        HttpContext context,
        IPasswordResetService passwordResetService,
        CancellationToken cancellationToken)
    {
        context.Response.Headers.CacheControl = "no-store";
        if (!EndpointUser.TryGetUserId(user, out var adminUserId))
            return ApiProblemResults.Unauthorized();

        var result = await passwordResetService.CreateAdminResetAsync(adminUserId, request, cancellationToken);
        if (result.Reset is null)
            return ApiProblemResults.BadRequest(result.Error ?? "Could not create password reset link.");

        return TypedResults.Created($"/admin/password-resets/{result.Reset.Id}", result.Reset);
    }
}
