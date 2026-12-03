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

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<TodoGroupMember>()
                .HasKey(m => new { m.UserId, m.TodoGroupId });

            modelBuilder.Entity<User>()
                .HasIndex(u => u.Email)
                .IsUnique();
        }
    }
}
