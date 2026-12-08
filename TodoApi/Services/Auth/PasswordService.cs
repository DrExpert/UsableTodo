using Microsoft.AspNetCore.Identity;
using TodoApi.Models.Auth;

namespace TodoApi.Services.Auth;

public sealed class PasswordService : IPasswordService
{
    private readonly PasswordHasher<User> _hasher = new();
    private const string DummyPassword = "TodoApi-dummy-password-never-valid";
    private readonly string _pepper;
    private readonly User _dummyUser = new();

    public PasswordService(IConfiguration config)
    {
        _pepper = config["Security:PasswordPepper"]
            ?? throw new InvalidOperationException("Missing Security:PasswordPepper configuration.");
        _dummyUser.PasswordHash = _hasher.HashPassword(_dummyUser, DummyPassword + _pepper);
    }

    public string HashPassword(User user, string plainPassword)
    {
        return _hasher.HashPassword(user, $"{plainPassword}{_pepper}");
    }

    public PasswordVerificationStatus VerifyPassword(User user, string plainPassword)
    {
        var result = _hasher.VerifyHashedPassword(user, user.PasswordHash, $"{plainPassword}{_pepper}");
        return result switch
        {
            PasswordVerificationResult.Success => PasswordVerificationStatus.Success,
            PasswordVerificationResult.SuccessRehashNeeded => PasswordVerificationStatus.SuccessRehashNeeded,
            _ => PasswordVerificationStatus.Failed
        };
    }

    public PasswordVerificationStatus VerifyDummyPassword(string plainPassword) =>
        VerifyPassword(_dummyUser, plainPassword);
}
