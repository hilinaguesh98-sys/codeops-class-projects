namespace AddisEats.Api.Services;

public enum FileStorageArea
{
    MenuPhotos,
    CourierConfirmations
}

public interface IFileStorage
{
    Task<string> SaveAsync(
        FileStorageArea area,
        string extension,
        Stream content,
        CancellationToken cancellationToken);

    Task<Stream?> OpenReadAsync(
        FileStorageArea area,
        string storedFileName,
        CancellationToken cancellationToken);

    Task DeleteAsync(
        FileStorageArea area,
        string storedFileName,
        CancellationToken cancellationToken);
}
