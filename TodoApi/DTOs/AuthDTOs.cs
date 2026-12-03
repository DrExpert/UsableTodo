namespace TodoApi.DTOs
{
    public sealed record RegisterRequest(string Username, string Email, string Password);

    public sealed record LoginRequest(string Email, string Password);

    public sealed record AuthResponse(string Token, int UserId, string Username, string Email);
}
