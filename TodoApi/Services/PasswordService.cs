using Microsoft.AspNetCore.Identity;
using TodoApi.Models;

namespace TodoApi.Services
{
    public class PasswordService(IConfiguration config) : IPasswordService
    {
        private readonly PasswordHasher<User> _hasher = new();
        private readonly string _pepper = config["Security:PasswordPepper"]
            ?? throw new InvalidOperationException("Missing Security:PasswordPepper configuration.");

        public string HashPassword(User user, string plainPassword)
        {
            return _hasher.HashPassword(user, $"{plainPassword}{_pepper}");
        }

        public bool VerifyPassword(User user, string plainPassword)
        {
            var result = _hasher.VerifyHashedPassword(user, user.PasswordHash, $"{plainPassword}{_pepper}");
            return result is PasswordVerificationResult.Success
                or PasswordVerificationResult.SuccessRehashNeeded;
        }
    }
}
