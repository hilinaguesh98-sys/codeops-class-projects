namespace AddisEats.Api.Models;

public enum UserRole
{
    Customer,
    Restaurant,
    Courier
}

public sealed class User
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required string EthiopianMobileNumber { get; init; }
    public required string PasswordHash { get; set; }
    public required UserRole Role { get; init; }
    public int? RestaurantId { get; init; }
    public bool RestaurantVerified { get; init; }
}
