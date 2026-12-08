using TodoApi.Models.Auth;

namespace TodoApi.Services.Auth;

public interface IJwtTokenService
{
    string GenerateToken(User user);
}
