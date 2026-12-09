using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using TodoApi.Data;
using TodoApi.DTOs;
using TodoApi.Models.Auth;
using TodoApi.Models.TodoGroups;
using TodoApi.Models.Todos;
using TodoApi.Services.TodoGroups;
using TodoApi.Services.Todos.Queries;

namespace TodoApi.Tests;

public sealed class TodoGroupAccessTests
{
    [Fact]
    public async Task AddMember_enforces_owner_role_and_handles_conflicts()
    {
        await using var connection = await CreateDatabaseAsync();
        await using var db = CreateDbContext(connection);
        var owner = await SeedUserAsync(db, "owner@example.com");
        var member = await SeedUserAsync(db, "member@example.com");
        var outsider = await SeedUserAsync(db, "outsider@example.com");

        var groupService = new TodoGroupService(db);
        var created = await groupService.CreateGroupAsync(new CreateTodoGroupRequest("Household"), owner.Id);
        var groupId = created.Group!.Id;

        var added = await groupService.AddMemberAsync(groupId, new AddGroupMemberRequest("member@example.com"), owner.Id);
        var duplicate = await groupService.AddMemberAsync(groupId, new AddGroupMemberRequest("member@example.com"), owner.Id);
        var missing = await groupService.AddMemberAsync(groupId, new AddGroupMemberRequest("unknown@example.com"), owner.Id);
        var forbidden = await groupService.AddMemberAsync(groupId, new AddGroupMemberRequest("outsider@example.com"), member.Id);
        var notMember = await groupService.AddMemberAsync(groupId, new AddGroupMemberRequest("outsider@example.com"), outsider.Id);

        Assert.Equal(AddMemberResult.Success, added);
        Assert.Equal(AddMemberResult.AlreadyMember, duplicate);
        Assert.Equal(AddMemberResult.UserNotFound, missing);
        Assert.Equal(AddMemberResult.Forbidden, forbidden);
        Assert.Equal(AddMemberResult.GroupNotFound, notMember);
    }

    [Fact]
    public async Task TodoQueryService_isolates_private_and_group_tasks_by_membership()
    {
        await using var connection = await CreateDatabaseAsync();
        await using var db = CreateDbContext(connection);
        var owner = await SeedUserAsync(db, "owner@example.com");
        var member = await SeedUserAsync(db, "member@example.com");
        var outsider = await SeedUserAsync(db, "outsider@example.com");

        var group = new TodoGroup { Name = "Shared" };
        db.TodoGroups.Add(group);
        await db.SaveChangesAsync();
        db.TodoGroupMembers.AddRange(
            new TodoGroupMember { TodoGroupId = group.Id, UserId = owner.Id, Role = GroupRole.Owner },
            new TodoGroupMember { TodoGroupId = group.Id, UserId = member.Id, Role = GroupRole.Member });

        var privateTodo = new Todo { Name = "Owner private", UserId = owner.Id };
        var groupTodo = new Todo { Name = "Group task", UserId = owner.Id, TodoGroupId = group.Id };
        db.Todos.AddRange(privateTodo, groupTodo);
        await db.SaveChangesAsync();

        var queryService = new TodoQueryService(db, TimeProvider.System);

        Assert.NotNull(await queryService.GetTodoAsync(groupTodo.Id, member.Id));
        Assert.Null(await queryService.GetTodoAsync(privateTodo.Id, member.Id));
        Assert.Null(await queryService.GetTodoAsync(groupTodo.Id, outsider.Id));
        Assert.Null(await queryService.GetTodoAsync(privateTodo.Id, outsider.Id));
    }

    private static async Task<User> SeedUserAsync(TodoDb db, string email)
    {
        var user = new User { Username = email.Split('@')[0], Email = email, PasswordHash = "hash" };
        db.Users.Add(user);
        await db.SaveChangesAsync();
        return user;
    }

    private static async Task<SqliteConnection> CreateDatabaseAsync()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = CreateDbContext(connection);
        await db.Database.EnsureCreatedAsync();
        return connection;
    }

    private static TodoDb CreateDbContext(SqliteConnection connection) =>
        new(new DbContextOptionsBuilder<TodoDb>().UseSqlite(connection).Options);
}
