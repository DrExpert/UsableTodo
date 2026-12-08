using TodoApi.Models.TodoGroups;
using TodoApi.Models.Todos;

namespace TodoApi.Models.Auth;

public sealed class User
{
    public int Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public UserRole Role { get; set; } = UserRole.Member;
    public int TokenVersion { get; set; }
    public bool EmailVerified { get; set; } = true;
    public string? EmailVerificationTokenHash { get; set; }
    public DateTimeOffset? EmailVerificationExpiresAtUtc { get; set; }

    public List<Todo> CreatedTodos { get; set; } = [];
    public List<TodoGroupMember> GroupMemberships { get; set; } = [];
}

public enum UserRole
{
    Member = 0,
    Admin = 1
}
