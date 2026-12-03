using TodoApi.Models;

namespace TodoApi.DTOs
{
    public sealed record CreateTodoGroupRequest(string Name);
    public sealed record AddGroupMemberRequest(string Email);
    public sealed record GroupMemberDTO(int UserId, string UserName, string Email, GroupRole Role);
    public sealed record TodoGroupSummaryDTO(int Id, string Name, GroupRole YourRole, int MemberCount);
    public sealed record TodoGroupDetailsDTO(int Id, string Name, List<GroupMemberDTO> Members);
    public sealed record CreateGroupResult(TodoGroupSummaryDTO? Group, string? Error);

    public enum AddMemberResult
    {
        Success,
        GroupNotFound,
        Forbidden,
        UserNotFound,
        AlreadyMember
    }
}