using AddisEats.Api.Filters;
using AddisEats.Api.Models;
using AddisEats.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AddisEats.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/menu-items")]
public sealed class MenuItemPhotosController : ControllerBase
{
    private readonly MenuStore _menus;
    private readonly PhotoFileManager _photos;
    private readonly PhotoMetadataStore _metadata;

    public MenuItemPhotosController(
        MenuStore menus,
        PhotoFileManager photos,
        PhotoMetadataStore metadata)
    {
        _menus = menus;
        _photos = photos;
        _metadata = metadata;
    }

    [HttpPost("{id:int}/photo")]
    [Authorize(Roles = "Restaurant")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(PhotoUploadValidator.MaxFileSizeBytes)]
    [CatalogueRequestSizeLimit]
    [ProducesResponseType(typeof(PhotoUploadReceipt), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(PhotoUploadError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(PhotoUploadError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(PhotoUploadError), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(PhotoUploadError), StatusCodes.Status413PayloadTooLarge)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status415UnsupportedMediaType)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<PhotoUploadReceipt>> Upload(
        int id,
        IFormFile? file,
        CancellationToken cancellationToken)
    {
        if (!_menus.TryGetById(id, out var menuItem) || menuItem is null)
        {
            return NotFound(new PhotoUploadError(
                "MENU_ITEM_NOT_FOUND",
                "The menu item does not exist."));
        }

        var restaurantId = User.FindFirst("restaurant_id")?.Value;
        if (!string.Equals(
            restaurantId,
            menuItem.RestaurantId.ToString(),
            StringComparison.Ordinal))
        {
            return StatusCode(StatusCodes.Status403Forbidden, new PhotoUploadError(
                "MENU_PHOTO_NOT_OWNED",
                "Only the owning restaurant can change this menu photo."));
        }

        await using var content = file?.OpenReadStream();
        var failure = await PhotoUploadValidator.ValidateAsync(file, content, cancellationToken);
        if (failure is not null)
        {
            return StatusCode(
                failure.StatusCode,
                new PhotoUploadError(failure.Code, failure.Message));
        }

        var extension = PhotoUploadValidator.GetAllowedExtension(file!.FileName);
        var storedPhoto = await _photos.ReplaceMenuPhotoAsync(
            id,
            extension,
            file.FileName,
            file.ContentType,
            file.Length,
            content!,
            cancellationToken);
        var receipt = ToReceipt(storedPhoto);
        return CreatedAtAction(nameof(GetPhoto), new { id }, receipt);
    }

    [HttpGet("{id:int}/photo")]
    [AllowAnonymous]
    [Produces("image/jpeg", "image/png")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(PhotoUploadError), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetPhoto(int id, CancellationToken cancellationToken)
    {
        Response.Headers["Cache-Control"] = "public, max-age=3600";
        if (!_menus.TryGetById(id, out var menuItem) || menuItem is null)
        {
            return NotFound(new PhotoUploadError(
                "MENU_ITEM_NOT_FOUND",
                "The menu item does not exist."));
        }

        var photo = _metadata.GetMenuPhoto(id);
        if (photo is null)
        {
            return NotFound(new PhotoUploadError(
                "MENU_PHOTO_NOT_FOUND",
                "No photo has been uploaded for this menu item."));
        }

        var content = await _photos.OpenMenuPhotoAsync(photo.StoredFileName, cancellationToken);
        if (content is null)
        {
            return NotFound(new PhotoUploadError(
                "MENU_PHOTO_FILE_NOT_FOUND",
                "The stored menu photo is unavailable."));
        }

        return File(content, photo.ContentType);
    }

    private static PhotoUploadReceipt ToReceipt(StoredPhotoMetadata photo) =>
        new(photo.OriginalFileName, photo.ContentType, photo.Size);
}
