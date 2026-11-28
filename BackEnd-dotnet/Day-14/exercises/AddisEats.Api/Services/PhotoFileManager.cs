using AddisEats.Api.Models;

namespace AddisEats.Api.Services;

public sealed class PhotoFileManager
{
    private readonly IFileStorage _storage;
    private readonly PhotoMetadataStore _metadata;

    public PhotoFileManager(IFileStorage storage, PhotoMetadataStore metadata)
    {
        _storage = storage;
        _metadata = metadata;
    }

    public async Task<StoredPhotoMetadata> ReplaceMenuPhotoAsync(
        int menuItemId,
        string extension,
        string originalFileName,
        string contentType,
        long size,
        Stream content,
        CancellationToken cancellationToken)
    {
        var replacement = await SaveAsync(
            FileStorageArea.MenuPhotos,
            extension,
            originalFileName,
            contentType,
            size,
            content,
            cancellationToken);
        var previous = _metadata.ReplaceMenuPhoto(menuItemId, replacement);
        if (previous is not null)
        {
            await _storage.DeleteAsync(
                FileStorageArea.MenuPhotos,
                previous.StoredFileName,
                cancellationToken);
        }

        return replacement;
    }

    public async Task<StoredPhotoMetadata> ReplaceCourierConfirmationAsync(
        int orderId,
        string extension,
        string originalFileName,
        string contentType,
        long size,
        Stream content,
        CancellationToken cancellationToken)
    {
        var replacement = await SaveAsync(
            FileStorageArea.CourierConfirmations,
            extension,
            originalFileName,
            contentType,
            size,
            content,
            cancellationToken);
        var previous = _metadata.ReplaceCourierConfirmation(orderId, replacement);
        if (previous is not null)
        {
            await _storage.DeleteAsync(
                FileStorageArea.CourierConfirmations,
                previous.StoredFileName,
                cancellationToken);
        }

        return replacement;
    }

    public Task<Stream?> OpenMenuPhotoAsync(
        string storedFileName,
        CancellationToken cancellationToken) =>
        _storage.OpenReadAsync(FileStorageArea.MenuPhotos, storedFileName, cancellationToken);

    public Task<Stream?> OpenCourierConfirmationAsync(
        string storedFileName,
        CancellationToken cancellationToken) =>
        _storage.OpenReadAsync(
            FileStorageArea.CourierConfirmations,
            storedFileName,
            cancellationToken);

    private async Task<StoredPhotoMetadata> SaveAsync(
        FileStorageArea area,
        string extension,
        string originalFileName,
        string contentType,
        long size,
        Stream content,
        CancellationToken cancellationToken)
    {
        var storedFileName = await _storage.SaveAsync(area, extension, content, cancellationToken);
        return new StoredPhotoMetadata(
            storedFileName,
            Path.GetFileName(originalFileName.Replace('\\', '/')),
            contentType,
            size);
    }
}
