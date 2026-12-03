using System.Runtime.CompilerServices;
using TodoApi.DTOs;

namespace TodoApi.Services
{
    public sealed record AuthResult(AuthResponse? Response, string? Error, bool IsUnauthorized = false, bool IsConflict = false);
    public interface IAuthService
    {
        Task<AuthResult> RegisterAsync(RegisterRequest request);
        Task<AuthResult> LoginAsync(LoginRequest request);
    }
}
