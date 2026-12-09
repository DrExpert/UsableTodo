using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TodoApi.Data;
using TodoApi.DTOs;
using TodoApi.Models.Auth;

namespace TodoApi.Services.Auth;

public sealed class PasswordResetService(
    TodoDb db,
    IPasswordService passwordService,
    IPasswordResetEmailQueue emailQueue,
    IEmailSender emailSender,
    IOptions<SmtpOptions> smtpOptions,
    TimeProvider timeProvider,
    ILogger<PasswordResetService> logger) : IPasswordResetService
{
    private const int MinPasswordLength = 15;
    private const int MaxPasswordLength = 128;
    private const int MaxEmailLength = 254;
    private const int SelfServiceLifetimeMinutes = 30;
    private const int MaxAdminLifetimeHours = 24;
    private readonly SmtpOptions _smtpOptions = smtpOptions.Value;

    public async Task<bool> RequestSelfServiceResetAsync(
        RequestPasswordResetRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!emailSender.IsConfigured)
            return false;

        var email = request.Email?.Trim().ToLowerInvariant();
        if (string.IsNullOrEmpty(email) || email.Length > MaxEmailLength || !AuthService.IsValidEmail(email))
            return true;

        var user = await db.Users
            .FirstOrDefaultAsync(candidate => candidate.Email == email, cancellationToken);
        if (user is null || !user.EmailVerified)
            return true;

        var now = timeProvider.GetUtcNow();
        await RevokeActiveTokensAsync(user.Id, now, cancellationToken);

        var token = GenerateToken();
        var resetToken = new PasswordResetToken
        {
            UserId = user.Id,
            TokenHash = HashToken(token),
            CreatedByUserId = null,
            CreatedAtUtc = now,
            ExpiresAtUtc = now.AddMinutes(SelfServiceLifetimeMinutes)
        };

        db.PasswordResetTokens.Add(resetToken);
        await db.SaveChangesAsync(cancellationToken);

        var resetUrl = $"{_smtpOptions.PublicBaseUrl!.TrimEnd('/')}/#reset={token}";
        if (!emailQueue.TryQueue(new PasswordResetEmail(user.Email, resetUrl)))
            logger.LogWarning("Password reset email queue is full for user {UserId}.", user.Id);

        return true;
    }

    public async Task<CreatePasswordResetResult> CreateAdminResetAsync(
        int adminUserId,
        AdminCreatePasswordResetRequest request,
        CancellationToken cancellationToken = default)
    {
        var email = request.Email?.Trim().ToLowerInvariant();
        if (string.IsNullOrEmpty(email) || email.Length > MaxEmailLength || !AuthService.IsValidEmail(email))
            return new CreatePasswordResetResult(null, "Invalid email address format.");

        if (request.ExpiresInHours is < 1 or > MaxAdminLifetimeHours)
        {
            return new CreatePasswordResetResult(
                null,
                $"Password reset expiry must be between 1 and {MaxAdminLifetimeHours} hours.");
        }

        var user = await db.Users
            .FirstOrDefaultAsync(candidate => candidate.Email == email, cancellationToken);
        if (user is null || !user.EmailVerified)
            return new CreatePasswordResetResult(null, "User not found.");

        var now = timeProvider.GetUtcNow();
        await RevokeActiveTokensAsync(user.Id, now, cancellationToken);

        var token = GenerateToken();
        var resetToken = new PasswordResetToken
        {
            UserId = user.Id,
            TokenHash = HashToken(token),
            CreatedByUserId = adminUserId,
            CreatedAtUtc = now,
            ExpiresAtUtc = now.AddHours(request.ExpiresInHours)
        };

        db.PasswordResetTokens.Add(resetToken);
        await db.SaveChangesAsync(cancellationToken);

        return new CreatePasswordResetResult(
            new PasswordResetCreatedResponse(resetToken.Id, token, user.Email, resetToken.ExpiresAtUtc));
    }

    public async Task<ConfirmPasswordResetResult> ConfirmResetAsync(
        ConfirmPasswordResetRequest request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Token))
            return new ConfirmPasswordResetResult(ConfirmPasswordResetStatus.InvalidToken, "Invalid or expired password reset token.");

        if (string.IsNullOrWhiteSpace(request.NewPassword) ||
            request.NewPassword.Length < MinPasswordLength ||
            request.NewPassword.Length > MaxPasswordLength)
        {
            return new ConfirmPasswordResetResult(
                ConfirmPasswordResetStatus.InvalidPassword,
                $"Password must be {MinPasswordLength}-{MaxPasswordLength} characters long.");
        }

        var tokenHash = HashToken(request.Token.Trim());
        var now = timeProvider.GetUtcNow();

        var resetToken = await db.PasswordResetTokens
            .Include(item => item.User)
            .FirstOrDefaultAsync(item => item.TokenHash == tokenHash, cancellationToken);

        if (resetToken is null ||
            resetToken.UsedAtUtc is not null ||
            resetToken.RevokedAtUtc is not null ||
            resetToken.ExpiresAtUtc <= now ||
            !resetToken.User.EmailVerified)
        {
            return new ConfirmPasswordResetResult(
                ConfirmPasswordResetStatus.InvalidToken,
                "Invalid or expired password reset token.");
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var claimed = await db.PasswordResetTokens
            .Where(item => item.Id == resetToken.Id &&
                           item.UsedAtUtc == null &&
                           item.RevokedAtUtc == null &&
                           item.ExpiresAtUtc > now)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(item => item.UsedAtUtc, now), cancellationToken);

        if (claimed == 0)
        {
            await transaction.RollbackAsync(cancellationToken);
            return new ConfirmPasswordResetResult(
                ConfirmPasswordResetStatus.InvalidToken,
                "Invalid or expired password reset token.");
        }

        var newHash = passwordService.HashPassword(resetToken.User, request.NewPassword);
        await db.Users
            .Where(user => user.Id == resetToken.UserId)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(user => user.PasswordHash, newHash)
                .SetProperty(user => user.TokenVersion, user => user.TokenVersion + 1), cancellationToken);

        await RevokeActiveTokensAsync(resetToken.UserId, now, cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new ConfirmPasswordResetResult(ConfirmPasswordResetStatus.Success);
    }

    private Task RevokeActiveTokensAsync(int userId, DateTimeOffset now, CancellationToken cancellationToken) =>
        db.PasswordResetTokens
            .Where(item => item.UserId == userId &&
                           item.UsedAtUtc == null &&
                           item.RevokedAtUtc == null)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(item => item.RevokedAtUtc, now), cancellationToken);

    private static string GenerateToken() =>
        Convert.ToHexString(RandomNumberGenerator.GetBytes(32));

    private static string HashToken(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
