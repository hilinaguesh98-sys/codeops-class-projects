namespace AddisEats.Api.Models;

public sealed record PhotoUploadError(string Code, string Message);

public sealed record PhotoUploadReceipt(
    string OriginalFileName,
    string ContentType,
    long Size);

public sealed record StoredPhotoMetadata(
    string StoredFileName,
    string OriginalFileName,
    string ContentType,
    long Size);
