namespace TodoApi.Models.Auth;

public sealed class UserInvitation
{
    public int Id { get; set; }
    public string TokenHash { get; set; } = string.Empty;
    public string? Email { get; set; }
    public int CreatedByUserId { get; set; }
    public User CreatedByUser { get; set; } = null!;
    public DateTimeOffset CreatedAtUtc { get; set; }
    public DateTimeOffset ExpiresAtUtc { get; set; }
    public DateTimeOffset? UsedAtUtc { get; set; }
    public DateTimeOffset? RevokedAtUtc { get; set; }
}
