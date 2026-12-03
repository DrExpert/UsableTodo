using TodoApi.Models;

namespace TodoApi.Services
{
    public interface IPasswordService
    {
        string HashPassword(User user, string plainPassword);
        bool VerifyPassword(User user, string plainPassword);
    }
}
