using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using TodoApi.Models;

namespace TodoApi.Services
{
    public sealed class JwtTokenService(IConfiguration config) : IJwtTokenService
    {
        public string GenerateToken(User user)
        {
            var key = config["Jwt:Key"]
                ?? throw new InvalidOperationException("Missing Jwt:Key configuration.");
            var issuer = config["Jwt:Issuer"] ?? "TodoApi";
            var audience = config["Jwt:Audience"] ?? "TodoApiUsers";
            var expiryMinutes = int.TryParse(config["Jwt:ExpiryMinutes"], out var mins) ? mins : 60;

            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
                new(JwtRegisteredClaimNames.Email, user.Email),
                new(ClaimTypes.Name, user.Username)
            };

            var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key));
            var credentials = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(expiryMinutes),
            signingCredentials: credentials);

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}
