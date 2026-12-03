using Microsoft.EntityFrameworkCore;
using TodoApi.Models;
namespace TodoApi.Data
{
    public sealed class TodoDb(DbContextOptions<TodoDb> options) : DbContext(options)
    {
        public DbSet<Todo> Todos => Set<Todo>();
        public DbSet<User> Users => Set<User>();
        public DbSet<TodoGroup> TodoGroups => Set<TodoGroup>();
        public DbSet<TodoGroupMember> TodoGroupMembers => Set<TodoGroupMember>();
        public DbSet<TodoSubtask> TodoSubtasks => Set<TodoSubtask>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<TodoGroupMember>()
                .HasKey(m => new { m.UserId, m.TodoGroupId });

            modelBuilder.Entity<User>()
                .HasIndex(u => u.Email)
                .IsUnique();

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
        }
    }
}
