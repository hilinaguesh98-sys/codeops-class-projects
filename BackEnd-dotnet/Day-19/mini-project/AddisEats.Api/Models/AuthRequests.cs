using System.ComponentModel.DataAnnotations;

namespace AddisEats.Api.Models;

/// <summary>Credentials and account details for customer registration.</summary>
public sealed record RegisterRequest
{
    /// <summary>The customer's display name.</summary>
    [Required, StringLength(80, MinimumLength = 2)]
    public required string Name { get; init; }

    /// <summary>The customer's notification email address.</summary>
    [Required, EmailAddress, StringLength(254)]
    public required string EmailAddress { get; init; }

    /// <summary>An Ethiopian mobile number in local or international format.</summary>
    [Required]
    [RegularExpression(@"^(?:0[79]\d{8}|\+251[79]\d{8})$")]
    public required string EthiopianMobileNumber { get; init; }

    /// <summary>Password used to authenticate this account.</summary>
    [Required, StringLength(128, MinimumLength = 12)]
    public required string Password { get; init; }
}

/// <summary>Credentials used to obtain an access and refresh token.</summary>
public sealed record LoginRequest
{
    /// <summary>The registered Ethiopian mobile number.</summary>
    [Required]
    [RegularExpression(@"^(?:0[79]\d{8}|\+251[79]\d{8})$")]
    public required string EthiopianMobileNumber { get; init; }

    /// <summary>The account password.</summary>
    [Required, StringLength(128)]
    public required string Password { get; init; }
}

/// <summary>Refresh token submitted to rotate or revoke a token pair.</summary>
public sealed record RefreshTokenRequest
{
    /// <summary>The opaque refresh token returned at login or refresh.</summary>
    [Required, StringLength(512, MinimumLength = 32)]
    public required string RefreshToken { get; init; }
}

/// <summary>Safe account details returned by authentication endpoints.</summary>
public sealed record UserResponse(Guid Id, string Name, string EthiopianMobileNumber, UserRole Role);

/// <summary>Access and refresh credentials with their expiry times.</summary>
public sealed record TokenPairResponse(
    string AccessToken,
    string TokenType,
    DateTimeOffset AccessTokenExpiresAt,
    string RefreshToken,
    DateTimeOffset RefreshTokenExpiresAt,
    UserResponse User);
