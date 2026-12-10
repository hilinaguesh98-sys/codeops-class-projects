using System.Collections.Concurrent;
using AddisEats.Api.Models;

namespace AddisEats.Api.Services;

public sealed class PhotoMetadataStore
{
    private readonly ConcurrentDictionary<int, StoredPhotoMetadata> _menuPhotos = new();
    private readonly ConcurrentDictionary<int, StoredPhotoMetadata> _courierConfirmations = new();

    public StoredPhotoMetadata? GetMenuPhoto(int menuItemId) =>
        _menuPhotos.TryGetValue(menuItemId, out var photo) ? photo : null;

    public StoredPhotoMetadata? ReplaceMenuPhoto(
        int menuItemId,
        StoredPhotoMetadata replacement)
    {
        _menuPhotos.TryGetValue(menuItemId, out var previous);
        _menuPhotos[menuItemId] = replacement;
        return previous;
    }

    public StoredPhotoMetadata? GetCourierConfirmation(int orderId) =>
        _courierConfirmations.TryGetValue(orderId, out var photo) ? photo : null;

    public StoredPhotoMetadata? ReplaceCourierConfirmation(
        int orderId,
        StoredPhotoMetadata replacement)
    {
        _courierConfirmations.TryGetValue(orderId, out var previous);
        _courierConfirmations[orderId] = replacement;
        return previous;
    }
}
