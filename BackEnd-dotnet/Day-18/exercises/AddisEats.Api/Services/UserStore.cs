using System.Collections.Concurrent;
using AddisEats.Api.Models;
using Microsoft.AspNetCore.Identity;

namespace AddisEats.Api.Services;

public sealed class UserStore
{
    private readonly ConcurrentDictionary<string, User> _users =
        new(StringComparer.Ordinal);
    private readonly PasswordHasher<User> _passwordHasher = new();

    public UserStore(IConfiguration configuration, IWebHostEnvironment environment)
    {
        if (!environment.IsDevelopment())
        {
            return;
        }

        SeedUser(configuration, "DemoUsers:CustomerOnePassword", "+251911000001", UserRole.Customer);
        SeedUser(configuration, "DemoUsers:CustomerTwoPassword", "+251911000002", UserRole.Customer);
        SeedUser(configuration, "DemoUsers:RestaurantPassword", "+251911000003", UserRole.Restaurant, 42, true);
        SeedUser(configuration, "DemoUsers:CourierPassword", "+251911000004", UserRole.Courier);
    }

    public bool TryRegister(string mobileNumber, string password, out User user)
    {
        user = new User
        {
            EthiopianMobileNumber = NormalizeEthiopianMobileNumber(mobileNumber),
            PasswordHash = string.Empty,
            Role = UserRole.Customer
        };
        user.PasswordHash = _passwordHasher.HashPassword(user, password);
        return _users.TryAdd(user.EthiopianMobileNumber, user);
    }

    public bool TryAuthenticate(string mobileNumber, string password, out User? user)
    {
        if (!_users.TryGetValue(NormalizeEthiopianMobileNumber(mobileNumber), out user))
        {
            return false;
        }

        var result = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, password);
        return result is PasswordVerificationResult.Success
            or PasswordVerificationResult.SuccessRehashNeeded;
    }

    private void SeedUser(
        IConfiguration configuration,
        string passwordKey,
        string mobileNumber,
        UserRole role,
        int? restaurantId = null,
        bool restaurantVerified = false)
    {
        var password = configuration[passwordKey];
        if (string.IsNullOrWhiteSpace(password) || password.Length < 12)
        {
            throw new InvalidOperationException(
                $"{passwordKey} must be configured with at least 12 characters using user-secrets or an environment variable.");
        }

        var user = new User
        {
            EthiopianMobileNumber = mobileNumber,
            PasswordHash = string.Empty,
            Role = role,
            RestaurantId = restaurantId,
            RestaurantVerified = restaurantVerified
        };
        user.PasswordHash = _passwordHasher.HashPassword(user, password);
        _users.TryAdd(mobileNumber, user);
    }

    private static string NormalizeEthiopianMobileNumber(string mobileNumber) =>
        mobileNumber.StartsWith('0')
            ? $"+251{mobileNumber[1..]}"
            : mobileNumber;
}
