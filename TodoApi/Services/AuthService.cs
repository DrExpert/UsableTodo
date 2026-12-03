using Microsoft.EntityFrameworkCore;
using TodoApi.Data;
using TodoApi.DTOs;
using TodoApi.Models;

namespace TodoApi.Services
{
    public sealed class AuthService(TodoDb db, IPasswordService passwordService, IJwtTokenService tokenService) : IAuthService
    {
        public async Task<AuthResult> RegisterAsync(RegisterRequest request)
        {

            var email = request.Email.Trim().ToLowerInvariant();
            var username = request.Username.Trim();

            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(request.Password))
                return new AuthResult(null, "Username, email and password are required.");

            if (request.Password.Length < 9)
                return new AuthResult(null, "Password must  be at least 9 characters long.");

            var emailExists = await db.Users.AnyAsync(u => u.Email == email);
            if (emailExists)
                return new AuthResult(null, "User with this email already exists", IsConflict: true);

            var user = new User
            {
                Username = username,
                Email = email
            };

            user.PasswordHash = passwordService.HashPassword(user, request.Password);

            db.Users.Add(user);
            await db.SaveChangesAsync();

            var token = tokenService.GenerateToken(user);
            return new AuthResult(new AuthResponse(token, user.Id, user.Username, user.Email), null);
        }

        public async Task<AuthResult> LoginAsync(LoginRequest request)
        {
            var email = request.Email.Trim().ToLowerInvariant();
            var user = await db.Users.FirstOrDefaultAsync(u => u.Email == email);

            if (user is null || !passwordService.VerifyPassword(user, request.Password))
                return new AuthResult(null, "Invalid Credentials", IsUnauthorized: true);

            var token = tokenService.GenerateToken(user);
            return new AuthResult(new AuthResponse(token, user.Id, user.Username, user.Email), null);
        }
    }
}
