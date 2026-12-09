using Microsoft.EntityFrameworkCore;
using TodoApi.Models.Auth;
using TodoApi.Models.TodoGroups;
using TodoApi.Models.Todos;
using TodoApi.Models.Todos.History;
using TodoApi.Models.Todos.Recurrence;

namespace TodoApi.Data;

public sealed class TodoDb(DbContextOptions<TodoDb> options) : DbContext(options)
{
    public DbSet<Todo> Todos => Set<Todo>();
    public DbSet<User> Users => Set<User>();
    public DbSet<UserInvitation> UserInvitations => Set<UserInvitation>();
    public DbSet<PasswordResetToken> PasswordResetTokens => Set<PasswordResetToken>();
    public DbSet<TodoGroup> TodoGroups => Set<TodoGroup>();
    public DbSet<TodoGroupMember> TodoGroupMembers => Set<TodoGroupMember>();
    public DbSet<TodoSubtask> TodoSubtasks => Set<TodoSubtask>();
    public DbSet<RecurringSeries> RecurringSeries => Set<RecurringSeries>();
    public DbSet<RecurrenceOccurrence> RecurrenceOccurrences => Set<RecurrenceOccurrence>();
    public DbSet<TaskOutcomeEvent> TaskOutcomeEvents => Set<TaskOutcomeEvent>();
    public DbSet<TaskStatsMonthly> TaskStatsMonthly => Set<TaskStatsMonthly>();
    public DbSet<TodoAttachment> TodoAttachments => Set<TodoAttachment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<TodoGroupMember>()
            .HasKey(m => new { m.UserId, m.TodoGroupId });

        modelBuilder.Entity<User>()
            .HasIndex(u => u.Email)
            .IsUnique();

        modelBuilder.Entity<User>()
            .Property(user => user.EmailVerified)
            .HasDefaultValue(true)
            .HasSentinel(true);

        modelBuilder.Entity<User>()
            .Property(user => user.EmailVerificationTokenHash)
            .HasMaxLength(64);

        modelBuilder.Entity<UserInvitation>(entity =>
        {
            entity.HasKey(invitation => invitation.Id);
            entity.Property(invitation => invitation.TokenHash)
                .HasMaxLength(64)
                .IsRequired();
            entity.Property(invitation => invitation.Email)
                .HasMaxLength(254);
            entity.HasIndex(invitation => invitation.TokenHash)
                .IsUnique();
            entity.HasIndex(invitation => new
            {
                invitation.UsedAtUtc,
                invitation.RevokedAtUtc,
                invitation.ExpiresAtUtc
            });
            entity.HasOne(invitation => invitation.CreatedByUser)
                .WithMany()
                .HasForeignKey(invitation => invitation.CreatedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<PasswordResetToken>(entity =>
        {
            entity.HasKey(reset => reset.Id);
            entity.Property(reset => reset.TokenHash)
                .HasMaxLength(64)
                .IsRequired();
            entity.HasIndex(reset => reset.TokenHash)
                .IsUnique();
            entity.HasIndex(reset => new
            {
                reset.UserId,
                reset.UsedAtUtc,
                reset.RevokedAtUtc,
                reset.ExpiresAtUtc
            });
            entity.HasOne(reset => reset.User)
                .WithMany()
                .HasForeignKey(reset => reset.UserId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(reset => reset.CreatedByUser)
                .WithMany()
                .HasForeignKey(reset => reset.CreatedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<TodoSubtask>(entity =>
        {
            entity.HasKey(s => s.Id);

            entity.Property(s => s.Title)
                .HasMaxLength(150)
                .IsRequired();

            entity.Property(s => s.IsCompleted)
                .HasDefaultValue(false);

            entity.Property(s => s.SortOrder)
                .HasDefaultValue(0);

            entity.HasOne(s => s.Todo)
                .WithMany(t => t.Subtasks)
                .HasForeignKey(s => s.TodoId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(s => new { s.TodoId, s.SortOrder });
        });

        modelBuilder.Entity<RecurrenceOccurrence>(entity =>
        {
            entity.HasOne(o => o.RecurringSeries)
                .WithMany(s => s.Occurrences)
                .HasForeignKey(o => o.RecurringSeriesId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(o => o.Todo)
                .WithOne(t => t.RecurrenceOccurrence)
                .HasForeignKey<RecurrenceOccurrence>(o => o.TodoId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasIndex(o => new { o.RecurringSeriesId, o.ScheduledDate })
                .IsUnique();

            entity.HasIndex(o => o.TodoId)
                .IsUnique();
        });

        modelBuilder.Entity<TaskOutcomeEvent>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.Property(e => e.TaskNameSnapshot)
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(e => e.TaskDescriptionSnapshot)
                .HasMaxLength(4000);

            entity.Property(e => e.TodoGroupNameSnapshot)
                .HasMaxLength(100);

            entity.Property(e => e.IsAggregated)
                .HasDefaultValue(false);

            entity.HasIndex(e => new { e.TaskInstanceKey, e.Type })
                .IsUnique();

            entity.HasIndex(e => new { e.UserId, e.EventDate });
            entity.HasIndex(e => new { e.UserId, e.TodoGroupIdSnapshot, e.EventDate });
        });

        modelBuilder.Entity<Todo>(entity =>
        {
            entity.HasIndex(todo => todo.TaskInstanceKey)
                .IsUnique();
        });

        modelBuilder.Entity<RecurringSeries>(entity =>
        {
            entity.HasIndex(series => series.TaskDefinitionKey)
                .IsUnique();
        });

        modelBuilder.Entity<RecurrenceOccurrence>(entity =>
        {
            entity.HasIndex(occurrence => occurrence.TaskInstanceKey)
                .IsUnique();
        });

        modelBuilder.Entity<TaskStatsMonthly>(entity =>
        {
            entity.HasKey(stats => stats.Id);

            entity.Property(stats => stats.TaskNameSnapshot)
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(stats => stats.TodoGroupNameSnapshot)
                .HasMaxLength(100);

            entity.HasIndex(stats => new
                {
                    stats.UserId,
                    stats.Year,
                    stats.Month,
                    stats.TaskDefinitionKey,
                    stats.Type,
                    stats.GroupKey,
                    stats.TodoGroupNameSnapshot,
                    stats.TaskNameSnapshot
                })
                .IsUnique();
        });

        modelBuilder.Entity<TodoAttachment>(entity =>
        {
            entity.HasKey(attachment => attachment.Id);
            entity.Property(attachment => attachment.FileName)
                .HasMaxLength(255)
                .IsRequired();
            entity.Property(attachment => attachment.ContentType)
                .HasMaxLength(50)
                .IsRequired();
            entity.Property(attachment => attachment.Extension)
                .HasMaxLength(10)
                .IsRequired();
            entity.ToTable(table => table.HasCheckConstraint(
                "CK_TodoAttachments_ExactlyOneParent",
                "(\"TodoId\" IS NOT NULL AND \"TodoSubtaskId\" IS NULL) OR " +
                "(\"TodoId\" IS NULL AND \"TodoSubtaskId\" IS NOT NULL)"));

            entity.HasOne(attachment => attachment.Todo)
                .WithMany(todo => todo.Attachments)
                .HasForeignKey(attachment => attachment.TodoId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(attachment => attachment.TodoSubtask)
                .WithMany(subtask => subtask.Attachments)
                .HasForeignKey(attachment => attachment.TodoSubtaskId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(attachment => attachment.TodoId);
            entity.HasIndex(attachment => attachment.TodoSubtaskId);
            entity.HasIndex(attachment => attachment.StorageKey)
                .IsUnique();
        });

    }
}
