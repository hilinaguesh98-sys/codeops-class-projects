namespace AddisEats.Api.Models;

public enum UserRole
{
    Customer,
    Restaurant,
    Courier,
    Admin
}

public sealed class User
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required string Name { get; init; }
    public required string EmailAddress { get; init; }
    public required string EthiopianMobileNumber { get; init; }
    public required string PasswordHash { get; set; }
    public UserRole Role { get; init; } = UserRole.Customer;
    public int? RestaurantId { get; init; }
    public bool IsVerifiedRestaurant { get; init; }
}
