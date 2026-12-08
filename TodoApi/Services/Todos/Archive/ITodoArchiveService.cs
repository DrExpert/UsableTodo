using TodoApi.Services.Todos;

namespace TodoApi.Services.Todos.Archive;

public interface ITodoArchiveService
{
    Task<TodoArchiveResult> ArchiveTodoAsync(
        int id,
        int userId,
        CancellationToken cancellationToken);

    Task<TodoArchiveResult> RestoreTodoAsync(
        int id,
        int userId,
        CancellationToken cancellationToken);
}
