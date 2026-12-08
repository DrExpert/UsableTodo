using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using TodoApi.Models.Auth;

namespace TodoApi.Services.Auth;

public sealed class JwtTokenService(IConfiguration config, TimeProvider timeProvider) : IJwtTokenService
{
    public const string TokenVersionClaim = "token_version";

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
            new(ClaimTypes.Name, user.Username),
            new(ClaimTypes.Role, user.Role.ToString()),
            new(TokenVersionClaim, user.TokenVersion.ToString())
        };

        var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key));
        var credentials = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
        issuer: issuer,
        audience: audience,
        claims: claims,
        expires: timeProvider.GetUtcNow().UtcDateTime.AddMinutes(expiryMinutes),
        signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
