using TodoApi.Models.Auth;

namespace TodoApi.Models.TodoGroups;

public enum GroupRole
{
    Member = 0,
    Owner = 1
}
public sealed class TodoGroupMember
{
    public int UserId { get; set; }
    public User User { get; set; } = null!;

    public int TodoGroupId { get; set; }
    public TodoGroup TodoGroup { get; set; } = null!;

    public GroupRole Role { get; set; } = GroupRole.Member;
}
