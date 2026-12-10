using AddisEats.Api.Filters;
using AddisEats.Api.Models;
using AddisEats.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AddisEats.Api.Controllers;

[ApiController]
[Authorize(Roles = "Courier")]
[Route("api/v1/orders/{orderId:int}/courier-confirmation")]
public sealed class CourierConfirmationsController : ControllerBase
{
    private readonly OrderStore _orders;
    private readonly PhotoFileManager _photos;
    private readonly PhotoMetadataStore _metadata;

    public CourierConfirmationsController(
        OrderStore orders,
        PhotoFileManager photos,
        PhotoMetadataStore metadata)
    {
        _orders = orders;
        _photos = photos;
        _metadata = metadata;
    }

    [HttpPost]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(PhotoUploadValidator.MaxFileSizeBytes)]
    [CatalogueRequestSizeLimit]
    [ProducesResponseType(typeof(PhotoUploadReceipt), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(PhotoUploadError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(PhotoUploadError), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(PhotoUploadError), StatusCodes.Status413PayloadTooLarge)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status415UnsupportedMediaType)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<PhotoUploadReceipt>> Upload(
        int orderId,
        IFormFile? file,
        CancellationToken cancellationToken)
    {
        Response.Headers["Cache-Control"] = "private, no-store";
        if (!_orders.TryGet(orderId, out var order) || order is null)
        {
            return NotFound(new PhotoUploadError(
                "ORDER_NOT_FOUND",
                "The order does not exist."));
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
        var storedPhoto = await _photos.ReplaceCourierConfirmationAsync(
            orderId,
            extension,
            file.FileName,
            file.ContentType,
            file.Length,
            content!,
            cancellationToken);
        var receipt = ToReceipt(storedPhoto);
        return CreatedAtAction(nameof(GetConfirmation), new { orderId }, receipt);
    }

    [HttpGet]
    [Produces("image/jpeg", "image/png")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(PhotoUploadError), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetConfirmation(
        int orderId,
        CancellationToken cancellationToken)
    {
        Response.Headers["Cache-Control"] = "private, no-store";
        if (!_orders.TryGet(orderId, out var order) || order is null)
        {
            return NotFound(new PhotoUploadError(
                "ORDER_NOT_FOUND",
                "The order does not exist."));
        }

        var photo = _metadata.GetCourierConfirmation(orderId);
        if (photo is null)
        {
            return NotFound(new PhotoUploadError(
                "COURIER_CONFIRMATION_NOT_FOUND",
                "No courier confirmation has been uploaded for this order."));
        }

        var content = await _photos.OpenCourierConfirmationAsync(
            photo.StoredFileName,
            cancellationToken);
        if (content is null)
        {
            return NotFound(new PhotoUploadError(
                "COURIER_CONFIRMATION_FILE_NOT_FOUND",
                "The stored courier confirmation is unavailable."));
        }

        return File(content, photo.ContentType);
    }

    private static PhotoUploadReceipt ToReceipt(StoredPhotoMetadata photo) =>
        new(photo.OriginalFileName, photo.ContentType, photo.Size);
}
