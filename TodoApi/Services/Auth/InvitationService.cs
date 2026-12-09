using System.Security.Cryptography;
using System.Text;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TodoApi.Data;
using TodoApi.DTOs;
using TodoApi.Models.Auth;

namespace TodoApi.Services.Auth;

public sealed class InvitationService(
    TodoDb db,
    IPasswordService passwordService,
    IInvitationEmailQueue emailQueue,
    IEmailSender emailSender,
    IOptions<SmtpOptions> smtpOptions,
    TimeProvider timeProvider,
    ILogger<InvitationService> logger) : IInvitationService
{
    private const int MinPasswordLength = 15;
    private const int MaxPasswordLength = 128;
    private const int MaxUsernameLength = 50;
    private const int MaxEmailLength = 254;
    private const int MaxInvitationLifetimeHours = 168;
    private readonly SmtpOptions _smtpOptions = smtpOptions.Value;

    public async Task<CreateInvitationResult> CreateAsync(
        int adminUserId,
        CreateInvitationRequest request)
    {
        var email = string.IsNullOrWhiteSpace(request.Email)
            ? null
            : request.Email.Trim().ToLowerInvariant();

        if (email is not null &&
            (email.Length > MaxEmailLength || !AuthService.IsValidEmail(email)))
        {
            return new CreateInvitationResult(null, "Invalid email address format.");
        }

        if (request.ExpiresInHours is < 1 or > MaxInvitationLifetimeHours)
            return new CreateInvitationResult(null, "Invitation expiry must be between 1 and 168 hours.");

        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        var now = timeProvider.GetUtcNow();
        var invitation = new UserInvitation
        {
            TokenHash = HashToken(token),
            Email = email,
            CreatedByUserId = adminUserId,
            CreatedAtUtc = now,
            ExpiresAtUtc = now.AddHours(request.ExpiresInHours)
        };

        db.UserInvitations.Add(invitation);
        await db.SaveChangesAsync();

        if (email is not null && emailSender.IsConfigured)
        {
            var invitationUrl = $"{_smtpOptions.PublicBaseUrl!.TrimEnd('/')}/#invite={token}";
            if (!emailQueue.TryQueue(new InvitationEmail(email, invitationUrl)))
                logger.LogWarning("Invitation email queue is full for invitation {InvitationId}.", invitation.Id);
        }

        return new CreateInvitationResult(
            new InvitationCreatedResponse(invitation.Id, token, email, invitation.ExpiresAtUtc));
    }

    public async Task<IReadOnlyList<InvitationResponse>> GetRecentAsync()
    {
        var invitations = await db.UserInvitations
            .OrderByDescending(invitation => invitation.Id)
            .Take(100)
            .Select(invitation => new InvitationResponse(
                invitation.Id,
                invitation.Email,
                invitation.CreatedAtUtc,
                invitation.ExpiresAtUtc,
                invitation.UsedAtUtc,
                invitation.RevokedAtUtc))
            .ToListAsync();

        return invitations
            .OrderByDescending(invitation => invitation.CreatedAtUtc)
            .ToList();
    }

    public async Task<bool> RevokeAsync(int invitationId)
    {
        var now = timeProvider.GetUtcNow();
        var invitation = await db.UserInvitations
            .SingleOrDefaultAsync(candidate => candidate.Id == invitationId);
        if (invitation is null ||
            invitation.UsedAtUtc is not null ||
            invitation.RevokedAtUtc is not null ||
            invitation.ExpiresAtUtc <= now)
        {
            return false;
        }

        invitation.RevokedAtUtc = now;
        await db.SaveChangesAsync();
        return true;
    }

    public async Task<AcceptInvitationResult> AcceptAsync(AcceptInvitationRequest request)
    {
        if (request is null ||
            string.IsNullOrWhiteSpace(request.Token) || request.Token.Length != 64 ||
            string.IsNullOrWhiteSpace(request.Username) ||
            string.IsNullOrWhiteSpace(request.Email) ||
            string.IsNullOrWhiteSpace(request.Password))
        {
            return InvalidInvitation();
        }

        var token = request.Token.Trim().ToUpperInvariant();
        if (!token.All(Uri.IsHexDigit))
            return InvalidInvitation();

        var email = request.Email.Trim().ToLowerInvariant();
        var username = request.Username.Trim();
        if (username.Length > MaxUsernameLength ||
            email.Length > MaxEmailLength || !AuthService.IsValidEmail(email) ||
            request.Password.Length < MinPasswordLength ||
            request.Password.Length > MaxPasswordLength)
        {
            return InvalidInvitation();
        }

        var tokenHash = HashToken(token);
        var now = timeProvider.GetUtcNow();
        await using var transaction = await db.Database.BeginTransactionAsync();
        var invitation = await db.UserInvitations
            .AsNoTracking()
            .Where(candidate => candidate.TokenHash == tokenHash &&
                                candidate.UsedAtUtc == null &&
                                candidate.RevokedAtUtc == null &&
                                candidate.ExpiresAtUtc > now)
            .Select(candidate => new { candidate.Id, candidate.Email })
            .SingleOrDefaultAsync();
        var existingUser = await db.Users.FirstOrDefaultAsync(user => user.Email == email);

        if (invitation is null ||
            (invitation.Email is not null && invitation.Email != email) ||
            (existingUser is not null &&
             (existingUser.EmailVerified || !string.Equals(invitation.Email, email, StringComparison.Ordinal))))
        {
            return InvalidInvitation();
        }

        var consumed = await db.UserInvitations
            .Where(candidate => candidate.Id == invitation.Id &&
                                candidate.UsedAtUtc == null &&
                                candidate.RevokedAtUtc == null &&
                                candidate.ExpiresAtUtc > now)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(candidate => candidate.UsedAtUtc, now));

        if (consumed != 1)
            return InvalidInvitation();

        var passwordHash = passwordService.HashPassword(new User(), request.Password);
        if (existingUser is not null)
        {
            existingUser.Username = username;
            existingUser.PasswordHash = passwordHash;
            existingUser.EmailVerified = true;
            existingUser.EmailVerificationTokenHash = null;
            existingUser.EmailVerificationExpiresAtUtc = null;
            existingUser.TokenVersion++;
        }
        else
        {
            db.Users.Add(new User
            {
                Username = username,
                Email = email,
                PasswordHash = passwordHash,
                Role = UserRole.Member,
                EmailVerified = true
            });
        }

        try
        {
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
            return new AcceptInvitationResult(AcceptInvitationStatus.Accepted);
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is SqliteException sqliteException &&
            sqliteException.SqliteExtendedErrorCode == 2067)
        {
            await transaction.RollbackAsync();
            db.ChangeTracker.Clear();
            return InvalidInvitation();
        }
    }

    private static AcceptInvitationResult InvalidInvitation() =>
        new(AcceptInvitationStatus.Invalid, "Invitation is invalid, expired, or already used.");

    private static string HashToken(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
