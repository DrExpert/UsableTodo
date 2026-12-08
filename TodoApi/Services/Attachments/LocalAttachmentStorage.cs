namespace TodoApi.Services.Attachments;

public sealed class LocalAttachmentStorage : IAttachmentStorage
{
    private readonly string _rootDirectory;

    public LocalAttachmentStorage(IHostEnvironment environment, IConfiguration configuration)
    {
        var configuredPath = configuration["Attachments:StoragePath"] ?? "App_Data/attachments";
        _rootDirectory = Path.GetFullPath(Path.IsPathRooted(configuredPath)
            ? configuredPath
            : Path.Combine(environment.ContentRootPath, configuredPath));
        Directory.CreateDirectory(_rootDirectory);
    }

    public async Task<Guid> SaveAsync(
        Stream content,
        string extension,
        CancellationToken cancellationToken)
    {
        var storageKey = Guid.NewGuid();
        var path = GetPath(storageKey, extension);
        try
        {
            await using var target = new FileStream(
                path,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None,
                81920,
                FileOptions.Asynchronous | FileOptions.SequentialScan);
            await content.CopyToAsync(target, cancellationToken);
            return storageKey;
        }
        catch
        {
            if (File.Exists(path))
                File.Delete(path);
            throw;
        }
    }

    public Task<Stream?> OpenReadAsync(
        Guid storageKey,
        string extension,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var path = GetPath(storageKey, extension);
        if (!File.Exists(path))
            return Task.FromResult<Stream?>(null);

        Stream stream = new FileStream(
            path,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            81920,
            FileOptions.Asynchronous | FileOptions.SequentialScan);
        return Task.FromResult<Stream?>(stream);
    }

    public Task DeleteAsync(
        Guid storageKey,
        string extension,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var path = GetPath(storageKey, extension);
        if (File.Exists(path))
            File.Delete(path);
        return Task.CompletedTask;
    }

    private string GetPath(Guid storageKey, string extension)
    {
        var safeExtension = extension.ToLowerInvariant() switch
        {
            ".png" => ".png",
            ".jpg" => ".jpg",
            ".webp" => ".webp",
            _ => throw new ArgumentOutOfRangeException(nameof(extension))
        };

        return Path.Combine(_rootDirectory, $"{storageKey:N}{safeExtension}");
    }
}
