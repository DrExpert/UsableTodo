using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using TodoApi.Data;
using TodoApi.DTOs;
using TodoApi.Models.Auth;
using TodoApi.Services.Auth;

namespace TodoApi.Tests;

public sealed class PasswordResetServiceTests
{
    private const string PasswordPepper = "test-password-pepper-with-at-least-32-bytes";

    [Fact]
    public async Task RequestSelfServiceReset_returns_false_when_smtp_is_not_configured()
    {
        await using var connection = await CreateDatabaseAsync();
        await using var db = CreateDbContext(connection);
        var queue = new StubEmailQueue();
        var service = CreateService(db, CreatePasswordService(), queue, smtpConfigured: false, new StubTimeProvider());

        var accepted = await service.RequestSelfServiceResetAsync(
            new RequestPasswordResetRequest("user@example.com"));

        Assert.False(accepted);
        Assert.Empty(queue.Sent);
        Assert.Empty(await db.PasswordResetTokens.ToListAsync());
    }

    [Fact]
    public async Task RequestSelfServiceReset_queues_email_and_stores_hash_for_verified_user()
    {
        await using var connection = await CreateDatabaseAsync();
        await using var db = CreateDbContext(connection);
        var passwordService = CreatePasswordService();
        var user = await SeedUserAsync(db, passwordService, "user@example.com", verified: true);
        var queue = new StubEmailQueue();
        var time = new StubTimeProvider(new DateTimeOffset(2026, 12, 9, 12, 0, 0, TimeSpan.Zero));
        var service = CreateService(db, passwordService, queue, smtpConfigured: true, time);

        var accepted = await service.RequestSelfServiceResetAsync(
            new RequestPasswordResetRequest(" USER@example.com "));

        Assert.True(accepted);
        var queued = Assert.Single(queue.Sent);
        Assert.Equal("user@example.com", queued.Email);
        Assert.StartsWith("https://todos.example.com/#reset=", queued.ResetUrl);

        var tokenInDb = await db.PasswordResetTokens.SingleAsync();
        Assert.Equal(user.Id, tokenInDb.UserId);
        Assert.Null(tokenInDb.CreatedByUserId);
        Assert.Equal(time.GetUtcNow().AddMinutes(30), tokenInDb.ExpiresAtUtc);
        var rawToken = queued.ResetUrl.Split("#reset=")[1];
        Assert.NotEqual(rawToken, tokenInDb.TokenHash);
    }

    [Fact]
    public async Task RequestSelfServiceReset_does_not_enumerate_unknown_or_unverified_accounts()
    {
        await using var connection = await CreateDatabaseAsync();
        await using var db = CreateDbContext(connection);
        var passwordService = CreatePasswordService();
        await SeedUserAsync(db, passwordService, "unverified@example.com", verified: false);
        var queue = new StubEmailQueue();
        var service = CreateService(db, passwordService, queue, smtpConfigured: true, new StubTimeProvider());

        var unknownAccepted = await service.RequestSelfServiceResetAsync(
            new RequestPasswordResetRequest("nobody@example.com"));
        var unverifiedAccepted = await service.RequestSelfServiceResetAsync(
            new RequestPasswordResetRequest("unverified@example.com"));

        Assert.True(unknownAccepted);
        Assert.True(unverifiedAccepted);
        Assert.Empty(queue.Sent);
        Assert.Empty(await db.PasswordResetTokens.ToListAsync());
    }

    [Fact]
    public async Task RequestSelfServiceReset_revokes_previous_active_tokens_for_user()
    {
        await using var connection = await CreateDatabaseAsync();
        await using var db = CreateDbContext(connection);
        var passwordService = CreatePasswordService();
        var user = await SeedUserAsync(db, passwordService, "user@example.com", verified: true);
        var queue = new StubEmailQueue();
        var time = new StubTimeProvider(new DateTimeOffset(2026, 12, 9, 12, 0, 0, TimeSpan.Zero));
        var service = CreateService(db, passwordService, queue, smtpConfigured: true, time);

        await service.RequestSelfServiceResetAsync(new RequestPasswordResetRequest("user@example.com"));
        time.Advance(TimeSpan.FromMinutes(5));
        await service.RequestSelfServiceResetAsync(new RequestPasswordResetRequest("user@example.com"));

        var tokens = await db.PasswordResetTokens.AsNoTracking().OrderBy(t => t.Id).ToListAsync();
        Assert.Equal(2, tokens.Count);
        Assert.NotNull(tokens[0].RevokedAtUtc);
        Assert.Null(tokens[1].RevokedAtUtc);

        var firstToken = queue.Sent[0].ResetUrl.Split("#reset=")[1];
        var firstResult = await service.ConfirmResetAsync(
            new ConfirmPasswordResetRequest(firstToken, "new-secure-passphrase-12345"));
        Assert.Equal(ConfirmPasswordResetStatus.InvalidToken, firstResult.Status);
    }

    [Fact]
    public async Task CreateAdminReset_generates_token_and_validates_inputs()
    {
        await using var connection = await CreateDatabaseAsync();
        await using var db = CreateDbContext(connection);
        var passwordService = CreatePasswordService();
        var admin = await SeedUserAsync(db, passwordService, "admin@example.com", verified: true, UserRole.Admin);
        var user = await SeedUserAsync(db, passwordService, "member@example.com", verified: true);
        var service = CreateService(db, passwordService, new StubEmailQueue(), smtpConfigured: false, new StubTimeProvider());

        var invalidHours = await service.CreateAdminResetAsync(
            admin.Id, new AdminCreatePasswordResetRequest("member@example.com", ExpiresInHours: 48));
        var missingUser = await service.CreateAdminResetAsync(
            admin.Id, new AdminCreatePasswordResetRequest("missing@example.com", ExpiresInHours: 12));
        var created = await service.CreateAdminResetAsync(
            admin.Id, new AdminCreatePasswordResetRequest("MEMBER@example.com", ExpiresInHours: 12));

        Assert.Null(invalidHours.Reset);
        Assert.Null(missingUser.Reset);
        Assert.NotNull(created.Reset);
        Assert.Equal(user.Email, created.Reset.Email);
        Assert.False(string.IsNullOrWhiteSpace(created.Reset.Token));
    }

    [Fact]
    public async Task ConfirmReset_updates_password_revokes_sessions_and_is_single_use()
    {
        await using var connection = await CreateDatabaseAsync();
        await using var db = CreateDbContext(connection);
        var passwordService = CreatePasswordService();
        var admin = await SeedUserAsync(db, passwordService, "admin@example.com", verified: true, UserRole.Admin);
        var user = await SeedUserAsync(db, passwordService, "member@example.com", verified: true);
        var time = new StubTimeProvider(new DateTimeOffset(2026, 12, 9, 12, 0, 0, TimeSpan.Zero));
        var service = CreateService(db, passwordService, new StubEmailQueue(), smtpConfigured: false, time);

        var created = await service.CreateAdminResetAsync(
            admin.Id, new AdminCreatePasswordResetRequest("member@example.com", ExpiresInHours: 6));
        var token = created.Reset!.Token;

        var tooShort = await service.ConfirmResetAsync(new ConfirmPasswordResetRequest(token, "short"));
        Assert.Equal(ConfirmPasswordResetStatus.InvalidPassword, tooShort.Status);

        var confirmed = await service.ConfirmResetAsync(
            new ConfirmPasswordResetRequest(token, "brand-new-secure-passphrase-123"));
        Assert.Equal(ConfirmPasswordResetStatus.Success, confirmed.Status);

        var updatedUser = await db.Users.AsNoTracking().SingleAsync(u => u.Id == user.Id);
        Assert.Equal(1, updatedUser.TokenVersion);
        Assert.Equal(
            PasswordVerificationStatus.Success,
            passwordService.VerifyPassword(updatedUser, "brand-new-secure-passphrase-123"));

        var reused = await service.ConfirmResetAsync(
            new ConfirmPasswordResetRequest(token, "another-passphrase-123456"));
        Assert.Equal(ConfirmPasswordResetStatus.InvalidToken, reused.Status);
    }

    [Fact]
    public async Task ConfirmReset_rejects_expired_token()
    {
        await using var connection = await CreateDatabaseAsync();
        await using var db = CreateDbContext(connection);
        var passwordService = CreatePasswordService();
        var admin = await SeedUserAsync(db, passwordService, "admin@example.com", verified: true, UserRole.Admin);
        await SeedUserAsync(db, passwordService, "member@example.com", verified: true);
        var time = new StubTimeProvider(new DateTimeOffset(2026, 12, 9, 12, 0, 0, TimeSpan.Zero));
        var service = CreateService(db, passwordService, new StubEmailQueue(), smtpConfigured: false, time);

        var created = await service.CreateAdminResetAsync(
            admin.Id, new AdminCreatePasswordResetRequest("member@example.com", ExpiresInHours: 1));
        time.Advance(TimeSpan.FromHours(1));

        var result = await service.ConfirmResetAsync(
            new ConfirmPasswordResetRequest(created.Reset!.Token, "brand-new-secure-passphrase-123"));

        Assert.Equal(ConfirmPasswordResetStatus.InvalidToken, result.Status);
    }

    private static PasswordService CreatePasswordService()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Security:PasswordPepper"] = PasswordPepper
            })
            .Build();
        return new PasswordService(configuration);
    }

    private static PasswordResetService CreateService(
        TodoDb db,
        IPasswordService passwordService,
        IPasswordResetEmailQueue queue,
        bool smtpConfigured,
        TimeProvider timeProvider)
    {
        var smtpOptions = Options.Create(smtpConfigured
            ? new SmtpOptions
            {
                Host = "smtp.example.com",
                Port = 587,
                FromAddress = "noreply@example.com",
                PublicBaseUrl = "https://todos.example.com"
            }
            : new SmtpOptions());

        return new PasswordResetService(
            db,
            passwordService,
            queue,
            new StubEmailSender(smtpConfigured),
            smtpOptions,
            timeProvider,
            NullLogger<PasswordResetService>.Instance);
    }

    private static async Task<User> SeedUserAsync(
        TodoDb db,
        IPasswordService passwordService,
        string email,
        bool verified,
        UserRole role = UserRole.Member)
    {
        var user = new User
        {
            Username = email.Split('@')[0],
            Email = email,
            EmailVerified = verified,
            Role = role
        };
        user.PasswordHash = passwordService.HashPassword(user, "initial-secure-passphrase-123");
        db.Users.Add(user);
        await db.SaveChangesAsync();
        return user;
    }

    private static async Task<SqliteConnection> CreateDatabaseAsync()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = CreateDbContext(connection);
        await db.Database.EnsureCreatedAsync();
        return connection;
    }

    private static TodoDb CreateDbContext(SqliteConnection connection) =>
        new(new DbContextOptionsBuilder<TodoDb>().UseSqlite(connection).Options);

    private sealed class StubEmailQueue : IPasswordResetEmailQueue
    {
        public List<PasswordResetEmail> Sent { get; } = [];
        public bool TryQueue(PasswordResetEmail email) { Sent.Add(email); return true; }
        public IAsyncEnumerable<PasswordResetEmail> ReadAllAsync(CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }

    private sealed class StubEmailSender(bool isConfigured) : IEmailSender
    {
        public bool IsConfigured => isConfigured;
        public Task SendInvitationAsync(InvitationEmail email, CancellationToken cancellationToken) => Task.CompletedTask;
        public Task SendPasswordResetAsync(PasswordResetEmail email, CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class StubTimeProvider(DateTimeOffset? initialUtc = null) : TimeProvider
    {
        private DateTimeOffset _utcNow = initialUtc ?? DateTimeOffset.UtcNow;
        public override DateTimeOffset GetUtcNow() => _utcNow;
        public void Advance(TimeSpan delta) => _utcNow = _utcNow.Add(delta);
    }
}
