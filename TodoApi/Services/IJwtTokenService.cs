using TodoApi.Models;

namespace TodoApi.Services
{
    public interface IJwtTokenService
    {
        string GenerateToken(User user);
    }
}
