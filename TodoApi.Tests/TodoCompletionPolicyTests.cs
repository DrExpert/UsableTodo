using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using TodoApi.Data;
using TodoApi.DTOs;
using TodoApi.Models.Auth;
using TodoApi.Models.Todos;
using TodoApi.Models.Todos.Recurrence;
using TodoApi.Services.Attachments;
using TodoApi.Services.Todos;
using TodoApi.Services.Todos.Commands;
using TodoApi.Services.Todos.Completion;
using TodoApi.Services.Todos.Recurrence;
using TodoApi.Services.Todos.Subtasks;

namespace TodoApi.Tests;

public sealed class TodoCompletionPolicyTests
{
    private static readonly DateTimeOffset FixedLocalNow =
        new(2026, 12, 9, 10, 0, 0, TimeSpan.FromHours(1));

    [Fact]
    public async Task CreateTodo_rejects_completing_task_with_future_start_date()
    {
        await using var connection = await CreateDatabaseAsync();
        await using var db = CreateDbContext(connection);
        var user = await SeedUserAsync(db);
        var service = CreateCommandService(db);

        var futureResult = await service.CreateTodoAsync(
            new CreateTodoRequest("Future task", IsComplete: true, StartDate: new DateOnly(2026, 12, 10)),
            user.Id);
        var todayResult = await service.CreateTodoAsync(
            new CreateTodoRequest("Today task", IsComplete: true, StartDate: new DateOnly(2026, 12, 9)),
            user.Id);

        Assert.Null(futureResult.Item);
        Assert.NotNull(futureResult.Error);
        Assert.NotNull(todayResult.Item);
        Assert.True(todayResult.Item.IsComplete);
    }

    [Fact]
    public async Task Put_and_Patch_reject_completing_task_before_start_or_scheduled_date()
    {
        await using var connection = await CreateDatabaseAsync();
        await using var db = CreateDbContext(connection);
        var user = await SeedUserAsync(db);
        var futureTask = new Todo
        {
            Name = "Future",
            UserId = user.Id,
            StartDate = new DateOnly(2026, 12, 12)
        };
        var scheduledTask = new Todo
        {
            Name = "Scheduled",
            UserId = user.Id
        };
        db.Todos.AddRange(futureTask, scheduledTask);
        await db.SaveChangesAsync();

        var series = new RecurringSeries
        {
            RecurrenceType = RecurrenceType.Daily,
            AnchorMode = RecurrenceAnchorMode.FromSchedule,
            OverdueBehavior = OverdueBehavior.Sticky,
            NextScheduledDate = new DateOnly(2026, 12, 12)
        };
        db.RecurringSeries.Add(series);
        await db.SaveChangesAsync();
        db.RecurrenceOccurrences.Add(new RecurrenceOccurrence
        {
            RecurringSeriesId = series.Id,
            ScheduledDate = new DateOnly(2026, 12, 11),
            TodoId = scheduledTask.Id
        });
        await db.SaveChangesAsync();

        var service = CreateCommandService(db);

        var putResult = await service.PutTodoAsync(
            futureTask.Id,
            new ReplaceTodoRequest("Future", true, StartDate: new DateOnly(2026, 12, 12)),
            user.Id);
        var patchFuture = await service.PatchTodoAsync(
            futureTask.Id,
            new TodoPatchDTO(IsComplete: true),
            user.Id);
        var patchScheduled = await service.PatchTodoAsync(
            scheduledTask.Id,
            new TodoPatchDTO(IsComplete: true),
            user.Id);

        Assert.Equal(UpdateResult.InvalidInput, putResult);
        Assert.Equal(UpdateResult.InvalidInput, patchFuture);
        Assert.Equal(UpdateResult.InvalidInput, patchScheduled);

        var clearDatesPatch = await service.PatchTodoAsync(
            futureTask.Id,
            new TodoPatchDTO(IsComplete: true, ClearDates: true),
            user.Id);
        Assert.Equal(UpdateResult.Success, clearDatesPatch);
    }

    [Fact]
    public async Task Subtask_completion_or_deletion_cannot_complete_future_or_archived_parent()
    {
        await using var connection = await CreateDatabaseAsync();
        await using var db = CreateDbContext(connection);
        var user = await SeedUserAsync(db);
        var futureTask = new Todo
        {
            Name = "Future parent",
            UserId = user.Id,
            StartDate = new DateOnly(2026, 12, 15),
            Subtasks = [new TodoSubtask { Title = "Step 1", IsCompleted = false }]
        };
        var archivedTask = new Todo
        {
            Name = "Archived parent",
            UserId = user.Id,
            ArchivedAtUtc = FixedLocalNow.ToUniversalTime(),
            Subtasks =
            [
                new TodoSubtask { Title = "Done", IsCompleted = true },
                new TodoSubtask { Title = "Last", IsCompleted = false }
            ]
        };
        db.Todos.AddRange(futureTask, archivedTask);
        await db.SaveChangesAsync();

        var subtaskService = CreateSubtaskService(db);

        var completeFutureSubtask = await subtaskService.UpdateSubtaskAsync(
            futureTask.Id,
            futureTask.Subtasks[0].Id,
            new UpdateSubtaskRequest(IsCompleted: true),
            user.Id);
        var deleteArchivedLastIncomplete = await subtaskService.DeleteSubtaskAsync(
            archivedTask.Id,
            archivedTask.Subtasks[1].Id,
            user.Id);

        Assert.Equal(SubtaskResult.InvalidInput, completeFutureSubtask);
        Assert.Equal(SubtaskResult.InvalidInput, deleteArchivedLastIncomplete);
        Assert.False((await db.Todos.AsNoTracking().SingleAsync(t => t.Id == futureTask.Id)).IsComplete);
        Assert.False((await db.Todos.AsNoTracking().SingleAsync(t => t.Id == archivedTask.Id)).IsComplete);
    }

    [Fact]
    public async Task Completing_all_subtasks_completes_active_parent_task()
    {
        await using var connection = await CreateDatabaseAsync();
        await using var db = CreateDbContext(connection);
        var user = await SeedUserAsync(db);
        var activeTask = new Todo
        {
            Name = "Active parent",
            UserId = user.Id,
            StartDate = new DateOnly(2026, 12, 9),
            Subtasks = [new TodoSubtask { Title = "Step 1", IsCompleted = false }]
        };
        db.Todos.Add(activeTask);
        await db.SaveChangesAsync();

        var subtaskService = CreateSubtaskService(db);
        var result = await subtaskService.UpdateSubtaskAsync(
            activeTask.Id,
            activeTask.Subtasks[0].Id,
            new UpdateSubtaskRequest(IsCompleted: true),
            user.Id);

        Assert.Equal(SubtaskResult.Success, result);
        Assert.True((await db.Todos.AsNoTracking().SingleAsync(t => t.Id == activeTask.Id)).IsComplete);
    }

    private static TodoCommandService CreateCommandService(TodoDb db) =>
        new(
            db,
            new NoOpCompletionService(),
            new TodoRecurrenceService(db, new FixedTimeProvider(FixedLocalNow)),
            new FixedTimeProvider(FixedLocalNow));

    private static TodoSubtaskService CreateSubtaskService(TodoDb db) =>
        new(
            db,
            new NoOpCompletionService(),
            new NoOpAttachmentStorage(),
            new FixedTimeProvider(FixedLocalNow),
            NullLogger<TodoSubtaskService>.Instance);

    private static async Task<User> SeedUserAsync(TodoDb db)
    {
        var user = new User { Username = "alex", Email = "alex@example.com", PasswordHash = "hash" };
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

    private sealed class FixedTimeProvider(DateTimeOffset localNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => localNow.ToUniversalTime();
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.CreateCustomTimeZone("Test", localNow.Offset, "Test", "Test");
    }

    private sealed class NoOpCompletionService : ITodoCompletionService
    {
        public Task HandleCompletionTransitionAsync(Todo todo, bool wasCompleteBeforeTransition, DateOnly? completedOn = null) =>
            Task.CompletedTask;
    }

    private sealed class NoOpAttachmentStorage : IAttachmentStorage
    {
        public Task<Guid> SaveAsync(Stream content, string extension, CancellationToken cancellationToken) =>
            Task.FromResult(Guid.NewGuid());
        public Task<Stream?> OpenReadAsync(Guid storageKey, string extension, CancellationToken cancellationToken) =>
            Task.FromResult<Stream?>(null);
        public Task DeleteAsync(Guid storageKey, string extension, CancellationToken cancellationToken) =>
            Task.CompletedTask;
    }
}
