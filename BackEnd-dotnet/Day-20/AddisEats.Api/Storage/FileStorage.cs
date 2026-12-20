namespace AddisEats.Api.Storage;

public interface IFileStorage
{
    Task<string> SaveAsync(Stream stream, string originalName, string contentType, CancellationToken cancellationToken);
    Task<Stream?> OpenAsync(string relativePath);
    Task DeleteAsync(string relativePath);
}

public sealed class LocalFileStorage(IHostEnvironment environment) : IFileStorage
{
    private readonly string _root = Path.Combine(environment.ContentRootPath, "..", "AddisEatsStorage");

    public async Task<string> SaveAsync(Stream stream, string originalName, string contentType, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(_root);
        var name = $"{Guid.NewGuid():N}{Path.GetExtension(originalName).ToLowerInvariant()}";
        await using var output = File.Create(Path.Combine(_root, name));
        await stream.CopyToAsync(output, cancellationToken);
        return name;
    }

    public Task<Stream?> OpenAsync(string relativePath)
    {
        var fullPath = Path.Combine(_root, relativePath);
        Stream? stream = File.Exists(fullPath) ? File.OpenRead(fullPath) : null;
        return Task.FromResult(stream);
    }

    public Task DeleteAsync(string relativePath)
    {
        var fullPath = Path.Combine(_root, relativePath);
        if (File.Exists(fullPath))
            File.Delete(fullPath);
        return Task.CompletedTask;
    }
}
