namespace TodoApi.Services.Attachments;

public interface IAttachmentStorage
{
    Task<Guid> SaveAsync(Stream content, string extension, CancellationToken cancellationToken);
    Task<Stream?> OpenReadAsync(Guid storageKey, string extension, CancellationToken cancellationToken);
    Task DeleteAsync(Guid storageKey, string extension, CancellationToken cancellationToken);
}
