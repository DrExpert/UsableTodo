using Microsoft.EntityFrameworkCore;
using TodoApi.Data;
using TodoApi.Models.Auth;

namespace TodoApi.Services.Auth;

public static class BootstrapAdminInitializer
{
    private const int MinPasswordLength = 15;
    private const int MaxPasswordLength = 128;
    private const int MaxUsernameLength = 50;
    private const int MaxEmailLength = 254;

    public static async Task InitializeAsync(
        IServiceProvider services,
        IConfiguration configuration,
        CancellationToken cancellationToken = default)
    {
        var username = configuration["BootstrapAdmin:Username"]?.Trim();
        var email = configuration["BootstrapAdmin:Email"]?.Trim().ToLowerInvariant();
        var password = configuration["BootstrapAdmin:Password"];
        var hasAnyConfiguration =
            !string.IsNullOrWhiteSpace(username) ||
            !string.IsNullOrWhiteSpace(email) ||
            !string.IsNullOrWhiteSpace(password);

        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<TodoDb>();
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        if (await db.Users.AnyAsync(cancellationToken))
        {
            await transaction.RollbackAsync(cancellationToken);
            return;
        }

        if (!hasAnyConfiguration)
        {
            throw new InvalidOperationException(
                "The database has no users. Configure BootstrapAdmin credentials to create the first administrator.");
        }

        if (string.IsNullOrWhiteSpace(username) ||
            string.IsNullOrWhiteSpace(email) ||
            string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException(
                "BootstrapAdmin:Username, BootstrapAdmin:Email, and BootstrapAdmin:Password must all be configured together.");
        }

        if (username!.Length > MaxUsernameLength ||
            email!.Length > MaxEmailLength || !AuthService.IsValidEmail(email) ||
            password!.Length < MinPasswordLength || password.Length > MaxPasswordLength)
        {
            throw new InvalidOperationException(
                "BootstrapAdmin credentials are invalid. Use a valid email, a username up to 50 characters, and a 15-128 character password.");
        }

        var passwordService = scope.ServiceProvider.GetRequiredService<IPasswordService>();
        db.Users.Add(new User
        {
            Username = username,
            Email = email,
            PasswordHash = passwordService.HashPassword(new User(), password),
            Role = UserRole.Admin,
            EmailVerified = true
        });

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }
}
