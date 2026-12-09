namespace TodoApi.DTOs;

public sealed record LoginRequest(string Email, string Password);

public sealed record ChangePasswordRequest(string CurrentPassword, string NewPassword);

public sealed record AuthResponse(int UserId, string Username, string Email, bool IsAdmin = false);

public sealed record CsrfTokenResponse(string RequestToken, bool PasswordResetEmailEnabled = false);

public sealed record RequestPasswordResetRequest(string Email);

public sealed record ConfirmPasswordResetRequest(string Token, string NewPassword);

public sealed record AdminCreatePasswordResetRequest(string Email, int ExpiresInHours = 24);

public sealed record PasswordResetCreatedResponse(int Id, string Token, string Email, DateTimeOffset ExpiresAtUtc);

public sealed record CreateInvitationRequest(string? Email = null, int ExpiresInHours = 72);

public sealed record AcceptInvitationRequest(string Token, string Username, string Email, string Password);

public sealed record InvitationCreatedResponse(int Id, string Token, string? Email, DateTimeOffset ExpiresAtUtc);

public sealed record InvitationResponse(
    int Id,
    string? Email,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset ExpiresAtUtc,
    DateTimeOffset? UsedAtUtc,
    DateTimeOffset? RevokedAtUtc);
