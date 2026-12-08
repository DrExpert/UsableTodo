using System.Runtime.CompilerServices;
using TodoApi.DTOs;

namespace TodoApi.Services.Auth;

public sealed record AuthResult(
    AuthResponse? Response,
    string? Error,
    bool IsUnauthorized = false,
    string? Token = null);

public enum ChangePasswordStatus
{
    Success,
    Unauthorized,
    InvalidNewPassword
}

public sealed record ChangePasswordResult(ChangePasswordStatus Status, string? Error = null);

public interface IAuthService
{
    Task<AuthResult> LoginAsync(LoginRequest request);
    Task<ChangePasswordResult> ChangePasswordAsync(int userId, ChangePasswordRequest request);
    Task RevokeSessionsAsync(int userId);
}
