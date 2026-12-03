using Microsoft.EntityFrameworkCore;
using System.Diagnostics.CodeAnalysis;
using TodoApi.Data;
using TodoApi.DTOs;
using TodoApi.Models;

namespace TodoApi.Services
{
    public sealed class TodoGroupService(TodoDb db) : ITodoGroupService
    {
        private const int NameLimit = 100;
        public async Task<List<TodoGroupSummaryDTO>> GetUserGroupsAsync(int userId)
        {
            return await db.TodoGroupMembers
                .Where(m => m.UserId == userId)
                .Select(m => new TodoGroupSummaryDTO(
                    m.TodoGroupId,
                    m.TodoGroup.Name,
                    m.Role,
                    m.TodoGroup.Members.Count))
                .ToListAsync();
        }

        public async Task<TodoGroupDetailsDTO?> GetUserGroupDetailsAsync(int groupId, int userId)
        {
            var isMember = await db.TodoGroupMembers
                .AnyAsync(m => m.TodoGroupId == groupId && m.UserId == userId);

            if (!isMember) return null;

            return await db.TodoGroups
                .Where(g => g.Id == groupId)
                .Select(g => new TodoGroupDetailsDTO(
                    g.Id,
                    g.Name,
                    g.Members.Select(m => new GroupMemberDTO(
                        m.UserId,
                        m.User.Username,
                        m.User.Email,
                        m.Role
                        )).ToList()))
                .FirstOrDefaultAsync();
        }

        public async Task<CreateGroupResult> CreateGroupAsync(CreateTodoGroupRequest request, int userId)
        {
            var trimmed = request.Name?.Trim() ?? string.Empty;
            if (trimmed.Length == 0)
                return new CreateGroupResult(null, "Group name cannot be empty");
            if (trimmed.Length > NameLimit)
                return new CreateGroupResult(null, $"Group name cannot exceed {NameLimit}");

            var group = new TodoGroup
            {
                Name = trimmed,
                Members =
                [
                    new TodoGroupMember{
                        UserId = userId,
                        Role = GroupRole.Owner
                    }
                ]
            };
            db.TodoGroups.Add(group);
            await db.SaveChangesAsync();

            var summary = new TodoGroupSummaryDTO(group.Id, group.Name, GroupRole.Owner, 1);
            return new CreateGroupResult(summary, null);
        }

        public async Task<AddMemberResult> AddMemberAsync(int groupId, AddGroupMemberRequest request, int currentUserId)
        {
            var currentMembership = await db.TodoGroupMembers
                .FirstOrDefaultAsync(m => m.TodoGroupId == groupId && m.UserId == currentUserId);

            if (currentMembership is null)
                return AddMemberResult.GroupNotFound;

            if (currentMembership.Role != GroupRole.Owner)
                return AddMemberResult.Forbidden;

            var email = request.Email?.Trim().ToLowerInvariant() ?? string.Empty;
            if (email.Length == 0)
                return AddMemberResult.UserNotFound;

            var targetUser = await db.Users.FirstOrDefaultAsync(u => u.Email == email);
            if (targetUser is null)
                return AddMemberResult.UserNotFound;

            var alreadyMember = await db.TodoGroupMembers
                .AnyAsync(m => m.TodoGroupId == groupId && m.UserId == targetUser.Id);

            if (alreadyMember)
                return AddMemberResult.AlreadyMember;

            db.TodoGroupMembers.Add(new TodoGroupMember
            {
                TodoGroupId = groupId,
                UserId = targetUser.Id,
                Role = GroupRole.Member
            });

            await db.SaveChangesAsync();
            return AddMemberResult.Success;
        }
    }
}
