namespace AddisEats.Api.Services;

public sealed class LocalFileStorage : IFileStorage
{
    private static readonly HashSet<string> AllowedExtensions =
        new(StringComparer.OrdinalIgnoreCase) { ".jpg", ".jpeg", ".png" };

    private readonly string _rootDirectory;

    public LocalFileStorage(IWebHostEnvironment environment, IConfiguration configuration)
    {
        var configuredRoot = configuration["Storage:RootPath"];
        var defaultRoot = Path.Combine(
            environment.ContentRootPath,
            "..",
            "..",
            "..",
            "..",
            "local-data",
            "AddisEats");
        _rootDirectory = Path.GetFullPath(
            string.IsNullOrWhiteSpace(configuredRoot)
                ? defaultRoot
                : Path.IsPathRooted(configuredRoot)
                    ? configuredRoot
                    : Path.Combine(environment.ContentRootPath, configuredRoot));
    }

    public async Task<string> SaveAsync(
        FileStorageArea area,
        string extension,
        Stream content,
        CancellationToken cancellationToken)
    {
        if (!AllowedExtensions.Contains(extension))
        {
            throw new ArgumentException("Unsupported file extension.", nameof(extension));
        }

        var directory = GetAreaDirectory(area);
        Directory.CreateDirectory(directory);

        var fileName = $"{Guid.NewGuid():N}{extension.ToLowerInvariant()}";
        var path = Path.Combine(directory, fileName);
        await using var destination = new FileStream(
            path,
            FileMode.CreateNew,
            FileAccess.Write,
            FileShare.None,
            bufferSize: 81920,
            useAsync: true);
        await content.CopyToAsync(destination, cancellationToken);
        return fileName;
    }

    public Task<Stream?> OpenReadAsync(
        FileStorageArea area,
        string storedFileName,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var path = GetFilePath(area, storedFileName);
        Stream? stream = File.Exists(path)
            ? new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read)
            : null;
        return Task.FromResult(stream);
    }

    public Task DeleteAsync(
        FileStorageArea area,
        string storedFileName,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var path = GetFilePath(area, storedFileName);
        if (File.Exists(path))
        {
            File.Delete(path);
        }

        return Task.CompletedTask;
    }

    private string GetAreaDirectory(FileStorageArea area) =>
        Path.Combine(_rootDirectory, area switch
        {
            FileStorageArea.MenuPhotos => "menu-photos",
            FileStorageArea.CourierConfirmations => "courier-confirmations",
            _ => throw new ArgumentOutOfRangeException(nameof(area))
        });

    private string GetFilePath(FileStorageArea area, string storedFileName)
    {
        if (string.IsNullOrWhiteSpace(storedFileName) ||
            !string.Equals(
                Path.GetFileName(storedFileName),
                storedFileName,
                StringComparison.Ordinal))
        {
            throw new ArgumentException("Invalid stored file name.", nameof(storedFileName));
        }

        return Path.Combine(GetAreaDirectory(area), storedFileName);
    }
}
