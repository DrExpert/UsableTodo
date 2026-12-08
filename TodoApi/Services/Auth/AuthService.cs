using Microsoft.EntityFrameworkCore;
using System.Net.Mail;
using TodoApi.Data;
using TodoApi.DTOs;
using TodoApi.Models.Auth;

namespace TodoApi.Services.Auth;

public sealed class AuthService(
    TodoDb db,
    IPasswordService passwordService,
    IJwtTokenService tokenService) : IAuthService
{
    private const int MaxEmailLength = 254;
    private const int MinPasswordLength = 15;
    private const int MaxPasswordLength = 128;

    public async Task<AuthResult> LoginAsync(LoginRequest? request)
    {
        if (request is null ||
            string.IsNullOrWhiteSpace(request.Email) ||
            string.IsNullOrEmpty(request.Password))
        {
            return new AuthResult(null, "Invalid credentials.", IsUnauthorized: true);
        }

        var email = request.Email.Trim().ToLowerInvariant();
        if (email.Length > MaxEmailLength)
            return new AuthResult(null, "Invalid credentials.", IsUnauthorized: true);

        if (request.Password.Length > MaxPasswordLength)
            return new AuthResult(null, "Invalid credentials.", IsUnauthorized: true);

        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == email);

        if (user is null)
        {
            passwordService.VerifyDummyPassword(request.Password);
            return new AuthResult(null, "Invalid credentials.", IsUnauthorized: true);
        }

        var verification = passwordService.VerifyPassword(user, request.Password);
        if (verification is PasswordVerificationStatus.Failed || user.EmailVerified != true)
            return new AuthResult(null, "Invalid credentials.", IsUnauthorized: true);

        if (verification is PasswordVerificationStatus.SuccessRehashNeeded)
        {
            var previousHash = user.PasswordHash;
            var upgradedHash = passwordService.HashPassword(user, request.Password);
            var updated = await db.Users
                .Where(candidate => candidate.Id == user.Id && candidate.PasswordHash == previousHash)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(candidate => candidate.PasswordHash, upgradedHash));

            if (updated == 0)
                return new AuthResult(null, "Invalid credentials.", IsUnauthorized: true);
        }

        var token = tokenService.GenerateToken(user);
        return new AuthResult(
            new AuthResponse(user.Id, user.Username, user.Email, user.Role == UserRole.Admin),
            null,
            Token: token);
    }

    public async Task<ChangePasswordResult> ChangePasswordAsync(
        int userId,
        ChangePasswordRequest request)
    {
        var user = await db.Users.FirstOrDefaultAsync(candidate => candidate.Id == userId);
        if (user is null || string.IsNullOrEmpty(request.CurrentPassword) ||
            passwordService.VerifyPassword(user, request.CurrentPassword) is PasswordVerificationStatus.Failed)
        {
            return new ChangePasswordResult(ChangePasswordStatus.Unauthorized);
        }

        if (string.IsNullOrWhiteSpace(request.NewPassword) ||
            request.NewPassword.Length > MaxPasswordLength ||
            request.NewPassword.Length < MinPasswordLength ||
            string.Equals(request.CurrentPassword, request.NewPassword, StringComparison.Ordinal))
        {
            return new ChangePasswordResult(
                ChangePasswordStatus.InvalidNewPassword,
                $"New password must be {MinPasswordLength}-{MaxPasswordLength} characters and differ from the current password.");
        }

        var previousHash = user.PasswordHash;
        var newHash = passwordService.HashPassword(user, request.NewPassword);
        var updated = await db.Users
            .Where(candidate => candidate.Id == userId && candidate.PasswordHash == previousHash)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(candidate => candidate.PasswordHash, newHash)
                .SetProperty(candidate => candidate.TokenVersion, candidate => candidate.TokenVersion + 1));

        if (updated == 0)
            return new ChangePasswordResult(ChangePasswordStatus.Unauthorized);

        return new ChangePasswordResult(ChangePasswordStatus.Success);
    }

    public async Task RevokeSessionsAsync(int userId)
    {
        await db.Users
            .Where(user => user.Id == userId)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(user => user.TokenVersion, user => user.TokenVersion + 1));
    }

    internal static bool IsValidEmail(string email)
    {
        if (!MailAddress.TryCreate(email, out var parsed))
            return false;

        return string.Equals(parsed.Address, email, StringComparison.OrdinalIgnoreCase)
               && parsed.Host.Contains('.');
    }

}
