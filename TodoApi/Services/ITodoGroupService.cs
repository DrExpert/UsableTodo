using TodoApi.DTOs;

namespace TodoApi.Services
{
    public interface ITodoGroupService
    {
        Task<List<TodoGroupSummaryDTO>> GetUserGroupsAsync(int userId);
        Task<TodoGroupDetailsDTO?> GetUserGroupDetailsAsync(int groupId, int userId);
        Task<CreateGroupResult> CreateGroupAsync(CreateTodoGroupRequest request, int userId);
        Task<AddMemberResult> AddMemberAsync(int groupId, AddGroupMemberRequest request, int currentUserId);
    }
}
