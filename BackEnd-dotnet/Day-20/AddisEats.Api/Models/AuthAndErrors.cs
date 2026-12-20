namespace AddisEats.Api.Models;

public sealed class AppUser
{
    public int Id { get; init; }
    public string Mobile { get; init; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string Role { get; set; } = "Customer";
}

public sealed record RegisterRequest(string Mobile, string Password);
public sealed record LoginRequest(string Mobile, string Password);
public sealed record RefreshRequest(string RefreshToken);
public sealed record AuthResponse(string AccessToken, string RefreshToken, DateTimeOffset ExpiresAtUtc);
public sealed record Error(string Code, string Message);
public sealed record Result<T>(bool IsSuccess, T? Value, Error? Error);

public sealed class ComplaintRequest
{
    [System.ComponentModel.DataAnnotations.Required]
    [System.ComponentModel.DataAnnotations.StringLength(2000, MinimumLength = 3)]
    public string Text { get; init; } = string.Empty;
}
