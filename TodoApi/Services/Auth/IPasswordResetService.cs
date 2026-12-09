using TodoApi.DTOs;

namespace TodoApi.Services.Auth;

public sealed record CreatePasswordResetResult(
    PasswordResetCreatedResponse? Reset,
    string? Error = null);

public enum ConfirmPasswordResetStatus
{
    Success,
    InvalidToken,
    InvalidPassword
}

public sealed record ConfirmPasswordResetResult(
    ConfirmPasswordResetStatus Status,
    string? Error = null);

public interface IPasswordResetService
{
    Task<bool> RequestSelfServiceResetAsync(
        RequestPasswordResetRequest request,
        CancellationToken cancellationToken = default);

    Task<CreatePasswordResetResult> CreateAdminResetAsync(
        int adminUserId,
        AdminCreatePasswordResetRequest request,
        CancellationToken cancellationToken = default);

    Task<ConfirmPasswordResetResult> ConfirmResetAsync(
        ConfirmPasswordResetRequest request,
        CancellationToken cancellationToken = default);
}
