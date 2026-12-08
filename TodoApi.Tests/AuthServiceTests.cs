using System.Runtime.CompilerServices;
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

public sealed class AuthServiceTests
{
    private const string PasswordPepper = "test-password-pepper-with-at-least-32-bytes";

    [Fact]
    public async Task Register_rejects_password_shorter_than_fifteen_characters()
    {
        await using var connection = await CreateDatabaseAsync();
        await using var db = CreateDbContext(connection);
        var service = CreateService(db, new TestVerificationEmailQueue());

        var result = await service.RegisterAsync(
            new RegisterRequest("Test User", "test@example.com", "short123"));

        Assert.False(result.Accepted);
        Assert.Contains("at least 15", result.Error);
    }

    [Fact]
    public async Task Register_accepts_long_password_without_composition_rules()
    {
        await using var connection = await CreateDatabaseAsync();
        await using var db = CreateDbContext(connection);
        var queue = new TestVerificationEmailQueue();
        var service = CreateService(db, queue);

        var result = await service.RegisterAsync(
            new RegisterRequest("Test User", "test@example.com", "alllowercasepassword"));

        Assert.True(result.Accepted);
        Assert.Null(result.Error);
        Assert.Single(queue.Messages);
    }

    [Fact]
    public async Task Registration_is_generic_and_account_requires_email_verification_before_login()
    {
        await using var connection = await CreateDatabaseAsync();
        var queue = new TestVerificationEmailQueue();
        const string email = "test@example.com";
        const string password = "correct-horse-9";

        RegistrationResult firstRegistration;
        int userId;
        await using (var db = CreateDbContext(connection))
        {
            firstRegistration = await CreateService(db, queue).RegisterAsync(
                new RegisterRequest("Test User", " TEST@example.com ", password));
            var user = await db.Users.SingleAsync();
            userId = user.Id;
            Assert.False(user.EmailVerified);
            Assert.NotNull(user.EmailVerificationTokenHash);
        }

        Assert.True(firstRegistration.Accepted);
        Assert.Null(firstRegistration.Error);
        Assert.Single(queue.Messages);

        await using (var db = CreateDbContext(connection))
        {
            var service = CreateService(db, queue);
            var preVerificationLogin = await service.LoginAsync(new LoginRequest(email, password));
            Assert.Null(preVerificationLogin.Response);
            Assert.True(preVerificationLogin.IsUnauthorized);

            var token = ExtractVerificationToken(queue.Messages[0].VerificationUrl);
            Assert.True(await service.VerifyEmailAsync(token));
            Assert.False(await service.VerifyEmailAsync(token));

            var login = await service.LoginAsync(new LoginRequest("TEST@example.com", password));
            Assert.NotNull(login.Response);

            var badCurrentPassword = await service.ChangePasswordAsync(
                userId,
                new ChangePasswordRequest("incorrect", "replacement-password-9"));
            Assert.Equal(ChangePasswordStatus.Unauthorized, badCurrentPassword.Status);
        }

        await using (var db = CreateDbContext(connection))
        {
            var duplicateRegistration = await CreateService(db, queue).RegisterAsync(
                new RegisterRequest("Another Name", email, "different-long-password"));

            Assert.Equal(firstRegistration, duplicateRegistration);
            Assert.Single(queue.Messages);
            Assert.Equal("Test User", (await db.Users.SingleAsync()).Username);
        }

        await using (var db = CreateDbContext(connection))
        {
            var change = await CreateService(db, queue).ChangePasswordAsync(
                userId,
                new ChangePasswordRequest(password, "replacement-password-9"));

            Assert.Equal(ChangePasswordStatus.Success, change.Status);
        }

        await using (var db = CreateDbContext(connection))
        {
            var service = CreateService(db, queue);
            var oldPasswordLogin = await service.LoginAsync(new LoginRequest(email, password));
            var newPasswordLogin = await service.LoginAsync(
                new LoginRequest(email, "replacement-password-9"));

            Assert.Null(oldPasswordLogin.Response);
            Assert.NotNull(newPasswordLogin.Response);
        }
    }

    private static string ExtractVerificationToken(string verificationUrl)
    {
        var fragment = new Uri(verificationUrl).Fragment;
        return fragment["#verify=".Length..];
    }

    private static async Task<SqliteConnection> CreateDatabaseAsync()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        await using var db = CreateDbContext(connection);
        await db.Database.EnsureCreatedAsync();
        return connection;
    }

    private static TodoDb CreateDbContext(SqliteConnection connection)
    {
        var options = new DbContextOptionsBuilder<TodoDb>()
            .UseSqlite(connection)
            .Options;
        return new TodoDb(options);
    }

    private static AuthService CreateService(TodoDb db, TestVerificationEmailQueue queue)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Security:PasswordPepper"] = PasswordPepper
            })
            .Build();

        return new AuthService(
            db,
            new PasswordService(configuration),
            new TestJwtTokenService(),
            queue,
            Options.Create(new SmtpOptions { PublicBaseUrl = "https://todo.example.test" }),
            TimeProvider.System,
            NullLogger<AuthService>.Instance);
    }

    private sealed class TestVerificationEmailQueue : IVerificationEmailQueue
    {
        public List<VerificationEmail> Messages { get; } = [];

        public bool TryQueue(VerificationEmail email)
        {
            Messages.Add(email);
            return true;
        }

        public async IAsyncEnumerable<VerificationEmail> ReadAllAsync(
            [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            await Task.CompletedTask;
            yield break;
        }
    }

    private sealed class TestJwtTokenService : IJwtTokenService
    {
        public string GenerateToken(User user) => $"test-token-for-{user.Id}";
    }
}
