using System.Collections.Concurrent;
using AddisEats.Api.Models;
using Microsoft.AspNetCore.Identity;

namespace AddisEats.Api.Services;

public sealed class UserStore
{
    private readonly ConcurrentDictionary<string, User> _users =
        new(StringComparer.Ordinal);
    private readonly PasswordHasher<User> _passwordHasher = new();

    public bool TryRegister(
        string name,
        string emailAddress,
        string mobileNumber,
        string password,
        out User? user)
    {
        var normalizedNumber = NormalizeEthiopianMobileNumber(mobileNumber);
        var candidate = new User
        {
            Name = name.Trim(),
            EmailAddress = emailAddress.Trim(),
            EthiopianMobileNumber = normalizedNumber,
            PasswordHash = string.Empty,
            Role = UserRole.Customer
        };
        candidate.PasswordHash = _passwordHasher.HashPassword(candidate, password);
        if (_users.TryAdd(normalizedNumber, candidate))
        {
            user = candidate;
            return true;
        }

        user = null;
        return false;
    }

    public bool TryAuthenticate(string mobileNumber, string password, out User? user)
    {
        if (!_users.TryGetValue(NormalizeEthiopianMobileNumber(mobileNumber), out user))
        {
            return false;
        }

        var result = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, password);
        if (result == PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.PasswordHash = _passwordHasher.HashPassword(user, password);
        }

        return result is PasswordVerificationResult.Success
            or PasswordVerificationResult.SuccessRehashNeeded;
    }

    public bool TryGetById(Guid userId, out User? user)
    {
        user = _users.Values.FirstOrDefault(candidate => candidate.Id == userId);
        return user is not null;
    }

    private static string NormalizeEthiopianMobileNumber(string mobileNumber) =>
        mobileNumber.StartsWith('0')
            ? $"+251{mobileNumber[1..]}"
            : mobileNumber;
}
