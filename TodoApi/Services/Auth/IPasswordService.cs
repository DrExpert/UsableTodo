using TodoApi.Models.Auth;

namespace TodoApi.Services.Auth;

public enum PasswordVerificationStatus
{
    Failed,
    Success,
    SuccessRehashNeeded
}

public interface IPasswordService
{
    string HashPassword(User user, string plainPassword);
    PasswordVerificationStatus VerifyPassword(User user, string plainPassword);
    PasswordVerificationStatus VerifyDummyPassword(string plainPassword);
}
