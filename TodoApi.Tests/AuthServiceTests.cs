using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using TodoApi.Data;
using TodoApi.DTOs;
using TodoApi.Models.Auth;
using TodoApi.Services.Auth;

namespace TodoApi.Tests;

public sealed class AuthServiceTests
{
    private const string PasswordPepper = "test-password-pepper-with-at-least-32-bytes";

    [Fact]
    public async Task Login_accepts_verified_user_and_normalizes_email()
    {
        await using var connection = await CreateDatabaseAsync();
        await using var db = CreateDbContext(connection);
        var passwordService = CreatePasswordService();
        var user = new User
        {
            Username = "Test User",
            Email = "test@example.com",
            EmailVerified = true
        };
        user.PasswordHash = passwordService.HashPassword(user, "correct-password");
        db.Users.Add(user);
        await db.SaveChangesAsync();

        var result = await CreateService(db, passwordService).LoginAsync(
            new LoginRequest(" TEST@example.com ", "correct-password"));

        Assert.NotNull(result.Response);
        Assert.Equal(user.Id, result.Response.UserId);
        Assert.Equal(user.Username, result.Response.Username);
        Assert.False(result.Response.IsAdmin);
        Assert.Equal($"test-token-for-{user.Id}", result.Token);
    }

    [Fact]
    public async Task Login_rejects_unverified_user_and_wrong_password()
    {
        await using var connection = await CreateDatabaseAsync();
        await using var db = CreateDbContext(connection);
        var passwordService = CreatePasswordService();
        var user = new User
        {
            Username = "Test User",
            Email = "test@example.com",
            EmailVerified = false
        };
        user.PasswordHash = passwordService.HashPassword(user, "correct-password");
        db.Users.Add(user);
        await db.SaveChangesAsync();
        var service = CreateService(db, passwordService);

        var unverifiedLogin = await service.LoginAsync(
            new LoginRequest("test@example.com", "correct-password"));
        user.EmailVerified = true;
        await db.SaveChangesAsync();
        var wrongPasswordLogin = await service.LoginAsync(
            new LoginRequest("test@example.com", "wrong-password"));

        Assert.Null(unverifiedLogin.Response);
        Assert.True(unverifiedLogin.IsUnauthorized);
        Assert.Null(wrongPasswordLogin.Response);
        Assert.True(wrongPasswordLogin.IsUnauthorized);
    }

    [Fact]
    public async Task ChangePassword_updates_hash_and_revokes_existing_sessions()
    {
        await using var connection = await CreateDatabaseAsync();
        await using var db = CreateDbContext(connection);
        var passwordService = CreatePasswordService();
        var user = new User
        {
            Username = "Test User",
            Email = "test@example.com",
            EmailVerified = true
        };
        user.PasswordHash = passwordService.HashPassword(user, "current-password");
        db.Users.Add(user);
        await db.SaveChangesAsync();
        var service = CreateService(db, passwordService);

        var result = await service.ChangePasswordAsync(
            user.Id,
            new ChangePasswordRequest("current-password", "replacement-password"));

        Assert.Equal(ChangePasswordStatus.Success, result.Status);
        var updatedUser = await db.Users.AsNoTracking().SingleAsync(candidate => candidate.Id == user.Id);
        Assert.Equal(1, updatedUser.TokenVersion);
        Assert.Equal(
            PasswordVerificationStatus.Success,
            passwordService.VerifyPassword(updatedUser, "replacement-password"));

        await service.RevokeSessionsAsync(user.Id);

        Assert.Equal(2, await db.Users.Where(candidate => candidate.Id == user.Id)
            .Select(candidate => candidate.TokenVersion).SingleAsync());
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

    private static AuthService CreateService(TodoDb db, IPasswordService passwordService) =>
        new(db, passwordService, new TestJwtTokenService());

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

    private sealed class TestJwtTokenService : IJwtTokenService
    {
        public string GenerateToken(User user) => $"test-token-for-{user.Id}";
    }
}
