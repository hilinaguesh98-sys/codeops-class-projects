using Microsoft.AspNetCore.Http;

namespace AddisEats.Api.Services;

public sealed record PhotoValidationFailure(int StatusCode, string Code, string Message);

public static class PhotoUploadValidator
{
    public const long MaxFileSizeBytes = 5 * 1024 * 1024;
    private const int SignatureLength = 8;

    public static async Task<PhotoValidationFailure?> ValidateAsync(
        IFormFile? file,
        Stream? content,
        CancellationToken cancellationToken)
    {
        if (file is null || content is null)
        {
            return new PhotoValidationFailure(
                StatusCodes.Status400BadRequest,
                "PHOTO_FILE_REQUIRED",
                "Provide a photo file.");
        }

        if (file.Length == 0)
        {
            return new PhotoValidationFailure(
                StatusCodes.Status400BadRequest,
                "PHOTO_FILE_EMPTY",
                "The uploaded photo is empty.");
        }

        if (file.Length > MaxFileSizeBytes)
        {
            return new PhotoValidationFailure(
                StatusCodes.Status413PayloadTooLarge,
                "PHOTO_FILE_TOO_LARGE",
                "The photo must not exceed five megabytes.");
        }

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (extension is not ".jpg" and not ".jpeg" and not ".png")
        {
            return new PhotoValidationFailure(
                StatusCodes.Status400BadRequest,
                "PHOTO_EXTENSION_NOT_ALLOWED",
                "Allowed photo extensions are .jpg, .jpeg, and .png.");
        }

        var expectedContentType = extension == ".png" ? "image/png" : "image/jpeg";
        if (!string.Equals(file.ContentType, expectedContentType, StringComparison.OrdinalIgnoreCase))
        {
            return new PhotoValidationFailure(
                StatusCodes.Status400BadRequest,
                "PHOTO_CONTENT_TYPE_MISMATCH",
                "The declared content type does not match the file extension.");
        }

        var signature = new byte[SignatureLength];
        var bytesRead = 0;
        while (bytesRead < signature.Length)
        {
            var read = await content.ReadAsync(
                signature.AsMemory(bytesRead),
                cancellationToken);
            if (read == 0)
            {
                break;
            }

            bytesRead += read;
        }

        var validSignature = extension == ".png"
            ? bytesRead == SignatureLength &&
              signature.AsSpan().SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A })
            : bytesRead >= 3 &&
              signature[0] == 0xFF &&
              signature[1] == 0xD8 &&
              signature[2] == 0xFF;

        if (!content.CanSeek)
        {
            throw new InvalidOperationException("The uploaded form stream must support rewinding.");
        }

        content.Position = 0;
        return validSignature
            ? null
            : new PhotoValidationFailure(
                StatusCodes.Status400BadRequest,
                "PHOTO_SIGNATURE_INVALID",
                "The file signature does not match the declared image type.");
    }

    public static string GetAllowedExtension(string fileName) =>
        Path.GetExtension(fileName).ToLowerInvariant();
}
