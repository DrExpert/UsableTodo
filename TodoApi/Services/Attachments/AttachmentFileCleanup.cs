using TodoApi.Models.Todos;

namespace TodoApi.Services.Attachments;

internal static class AttachmentFileCleanup
{
    internal static async Task DeleteBestEffortAsync(
        IEnumerable<TodoAttachment> attachments,
        IAttachmentStorage storage,
        ILogger logger)
    {
        foreach (var attachment in attachments)
        {
            try
            {
                await storage.DeleteAsync(
                    attachment.StorageKey,
                    attachment.Extension,
                    CancellationToken.None);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                logger.LogWarning(
                    exception,
                    "Could not remove attachment file {StorageKey} after its record was deleted.",
                    attachment.StorageKey);
            }
        }
    }
}
