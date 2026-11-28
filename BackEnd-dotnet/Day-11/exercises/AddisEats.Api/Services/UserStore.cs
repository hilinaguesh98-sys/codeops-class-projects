using System.Collections.Concurrent;
using System.Security.Cryptography;
using AddisEats.Api.Models;
using Microsoft.AspNetCore.Identity;

namespace AddisEats.Api.Services;

public sealed class UserStore
{
    private readonly ConcurrentDictionary<string, User> _users =
        new(StringComparer.Ordinal);
    private readonly PasswordHasher<User> _passwordHasher = new();

    public UserStore()
    {
        SeedUser("+251911000001", UserRole.Customer);
        SeedUser("+251911000002", UserRole.Restaurant);
        SeedUser("+251911000003", UserRole.Courier);
    }

    public bool TryRegister(string mobileNumber, string password, out User user)
    {
        user = new User
        {
            EthiopianMobileNumber = mobileNumber,
            PasswordHash = string.Empty,
            Role = UserRole.Customer
        };
        user.PasswordHash = _passwordHasher.HashPassword(user, password);
        return _users.TryAdd(mobileNumber, user);
    }

    public bool TryAuthenticate(string mobileNumber, string password, out User? user)
    {
        if (!_users.TryGetValue(mobileNumber, out user))
        {
            return false;
        }

        var result = _passwordHasher.VerifyHashedPassword(
            user,
            user.PasswordHash,
            password);
        return result is PasswordVerificationResult.Success
            or PasswordVerificationResult.SuccessRehashNeeded;
    }

    public bool TryGetById(Guid userId, out User? user)
    {
        user = _users.Values.FirstOrDefault(candidate => candidate.Id == userId);
        return user is not null;
    }

    private void SeedUser(string mobileNumber, UserRole role)
    {
        var user = new User
        {
            EthiopianMobileNumber = mobileNumber,
            PasswordHash = string.Empty,
            Role = role
        };
        var oneTimePassword = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        user.PasswordHash = _passwordHasher.HashPassword(user, oneTimePassword);
        _users.TryAdd(mobileNumber, user);
    }
}
