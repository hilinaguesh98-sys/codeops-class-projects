using System.ComponentModel.DataAnnotations;

namespace AddisEats.Api.Models;

public sealed record RegisterRequest
{
    [Required]
    [RegularExpression(@"^(?:0[79]\d{8}|\+251[79]\d{8})$")]
    public required string EthiopianMobileNumber { get; init; }

    [Required]
    [StringLength(128, MinimumLength = 12)]
    public required string Password { get; init; }
}

public sealed record LoginRequest
{
    [Required]
    [RegularExpression(@"^(?:0[79]\d{8}|\+251[79]\d{8})$")]
    public required string EthiopianMobileNumber { get; init; }

    [Required]
    public required string Password { get; init; }
}

public sealed record RefreshRequest
{
    [Required]
    public required string RefreshToken { get; init; }
}

public sealed record LogoutRequest
{
    [Required]
    public required string RefreshToken { get; init; }
}

public sealed record AuthUserResponse(Guid Id, string EthiopianMobileNumber, UserRole Role);

public sealed record TokenPairResponse(
    string AccessToken,
    string TokenType,
    DateTimeOffset AccessTokenExpiresAt,
    string RefreshToken,
    DateTimeOffset RefreshTokenExpiresAt,
    AuthUserResponse User);
