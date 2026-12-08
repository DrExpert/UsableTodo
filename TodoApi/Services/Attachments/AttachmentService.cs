using Microsoft.EntityFrameworkCore;
using TodoApi.Data;
using TodoApi.DTOs;
using TodoApi.Models.Todos;
using TodoApi.Services.Todos;

namespace TodoApi.Services.Attachments;

public enum AttachmentResult
{
    Success,
    NotFound,
    InvalidInput
}

public sealed record AttachmentDownload(Stream Content, string ContentType, string FileName);

public interface IAttachmentService
{
    Task<IReadOnlyList<TodoAttachmentDTO>?> GetForTodoAsync(
        int todoId, int? subtaskId, int userId, CancellationToken cancellationToken);

    Task<(AttachmentResult Result, TodoAttachmentDTO? Attachment)> AddAsync(
        int todoId, int? subtaskId, int userId, IFormFile? file, CancellationToken cancellationToken);

    Task<(AttachmentResult Result, AttachmentDownload? Download)> OpenAsync(
        int todoId, int? subtaskId, int attachmentId, int userId, CancellationToken cancellationToken);

    Task<AttachmentResult> DeleteAsync(
        int todoId, int? subtaskId, int attachmentId, int userId, CancellationToken cancellationToken);
}

public sealed class AttachmentService(
    TodoDb db,
    IAttachmentStorage storage,
    TimeProvider timeProvider,
    ILogger<AttachmentService> logger) : IAttachmentService
{
    private const long MaxFileSizeBytes = 10 * 1024 * 1024;
    private const int MaxFileNameLength = 255;

    public async Task<IReadOnlyList<TodoAttachmentDTO>?> GetForTodoAsync(
        int todoId, int? subtaskId, int userId, CancellationToken cancellationToken)
    {
        var todo = await GetAccessibleTodoAsync(todoId, userId, cancellationToken);
        if (todo is null || !HasRequestedSubtask(todo, subtaskId))
            return null;

        var query = db.TodoAttachments.Where(attachment => attachment.TodoId == todoId);
        if (subtaskId is int id)
            query = db.TodoAttachments.Where(attachment => attachment.TodoSubtaskId == id);

        return await query.OrderBy(attachment => attachment.Id)
            .Select(attachment => new TodoAttachmentDTO(
                attachment.Id,
                attachment.FileName,
                attachment.ContentType,
                attachment.SizeBytes,
                attachment.CreatedAtUtc))
            .ToListAsync(cancellationToken);
    }

    public async Task<(AttachmentResult Result, TodoAttachmentDTO? Attachment)> AddAsync(
        int todoId, int? subtaskId, int userId, IFormFile? file, CancellationToken cancellationToken)
    {
        var todo = await GetAccessibleTodoAsync(todoId, userId, cancellationToken);
        if (todo is null || !HasRequestedSubtask(todo, subtaskId))
            return (AttachmentResult.NotFound, null);
        if (file is null || file.Length is <= 0 or > MaxFileSizeBytes)
            return (AttachmentResult.InvalidInput, null);

        var fileName = SanitizeFileName(file.FileName);
        if (fileName.Length == 0)
            return (AttachmentResult.InvalidInput, null);

        var format = DetectFormat(await ReadHeaderAsync(file, cancellationToken));
        if (format is null)
            return (AttachmentResult.InvalidInput, null);

        Guid storageKey;
        await using (var stream = file.OpenReadStream())
        {
            if (!stream.CanSeek)
                return (AttachmentResult.InvalidInput, null);
            stream.Position = 0;
            storageKey = await storage.SaveAsync(stream, format.Value.Extension, cancellationToken);
        }

        var attachment = new TodoAttachment
        {
            StorageKey = storageKey,
            Extension = format.Value.Extension,
            ContentType = format.Value.ContentType,
            FileName = fileName,
            SizeBytes = file.Length,
            CreatedAtUtc = timeProvider.GetUtcNow(),
            TodoId = subtaskId is null ? todoId : null,
            TodoSubtaskId = subtaskId
        };

        try
        {
            db.TodoAttachments.Add(attachment);
            await db.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            await storage.DeleteAsync(storageKey, format.Value.Extension, CancellationToken.None);
            throw;
        }

        return (AttachmentResult.Success, ToDto(attachment));
    }

    public async Task<(AttachmentResult Result, AttachmentDownload? Download)> OpenAsync(
        int todoId, int? subtaskId, int attachmentId, int userId, CancellationToken cancellationToken)
    {
        var todo = await GetAccessibleTodoAsync(todoId, userId, cancellationToken);
        if (todo is null || !HasRequestedSubtask(todo, subtaskId))
            return (AttachmentResult.NotFound, null);

        var attachment = await GetAttachmentQuery(todoId, subtaskId, attachmentId)
            .FirstOrDefaultAsync(cancellationToken);
        if (attachment is null)
            return (AttachmentResult.NotFound, null);

        var content = await storage.OpenReadAsync(
            attachment.StorageKey, attachment.Extension, cancellationToken);
        return content is null
            ? (AttachmentResult.NotFound, null)
            : (AttachmentResult.Success,
                new AttachmentDownload(content, attachment.ContentType, attachment.FileName));
    }

    public async Task<AttachmentResult> DeleteAsync(
        int todoId, int? subtaskId, int attachmentId, int userId, CancellationToken cancellationToken)
    {
        var todo = await GetAccessibleTodoAsync(todoId, userId, cancellationToken);
        if (todo is null || !HasRequestedSubtask(todo, subtaskId))
            return AttachmentResult.NotFound;

        var attachment = await GetAttachmentQuery(todoId, subtaskId, attachmentId)
            .FirstOrDefaultAsync(cancellationToken);
        if (attachment is null)
            return AttachmentResult.NotFound;

        db.TodoAttachments.Remove(attachment);
        await db.SaveChangesAsync(cancellationToken);
        await AttachmentFileCleanup.DeleteBestEffortAsync([attachment], storage, logger);
        return AttachmentResult.Success;
    }

    private Task<Todo?> GetAccessibleTodoAsync(int todoId, int userId, CancellationToken cancellationToken) =>
        db.AccessibleTodos(userId)
            .Include(todo => todo.Subtasks)
            .FirstOrDefaultAsync(todo => todo.Id == todoId, cancellationToken);

    private IQueryable<TodoAttachment> GetAttachmentQuery(int todoId, int? subtaskId, int attachmentId)
    {
        var query = db.TodoAttachments.Where(attachment => attachment.Id == attachmentId);
        return subtaskId is int id
            ? query.Where(attachment => attachment.TodoSubtaskId == id)
            : query.Where(attachment => attachment.TodoId == todoId);
    }

    private static bool HasRequestedSubtask(Todo todo, int? subtaskId) =>
        subtaskId is null || todo.Subtasks.Any(subtask => subtask.Id == subtaskId.Value);

    private static async Task<byte[]> ReadHeaderAsync(IFormFile file, CancellationToken cancellationToken)
    {
        await using var stream = file.OpenReadStream();
        var header = new byte[12];
        var read = await stream.ReadAsync(header.AsMemory(), cancellationToken);
        Array.Resize(ref header, read);
        return header;
    }

    private static (string Extension, string ContentType)? DetectFormat(byte[] header)
    {
        if (header.Length >= 8 && header.AsSpan(0, 8).SequenceEqual(
                new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }))
            return (".png", "image/png");

        if (header.Length >= 3 && header[0] == 0xff && header[1] == 0xd8 && header[2] == 0xff)
            return (".jpg", "image/jpeg");

        if (header.Length >= 12 && header.AsSpan(0, 4).SequenceEqual("RIFF"u8) &&
            header.AsSpan(8, 4).SequenceEqual("WEBP"u8))
            return (".webp", "image/webp");

        return null;
    }

    private static string SanitizeFileName(string? fileName)
    {
        var sanitized = Path.GetFileName((fileName ?? string.Empty).Replace('\\', '/')).Trim();
        if (sanitized.Length > MaxFileNameLength)
            sanitized = sanitized[^MaxFileNameLength..];
        return sanitized;
    }

    private static TodoAttachmentDTO ToDto(TodoAttachment attachment) => new(
        attachment.Id,
        attachment.FileName,
        attachment.ContentType,
        attachment.SizeBytes,
        attachment.CreatedAtUtc);
}
