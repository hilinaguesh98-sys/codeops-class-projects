using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using AddisEats.Api.Data;
using AddisEats.Api.Models;
using AddisEats.Api.Options;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace AddisEats.Api.Services;

public sealed class AuthService
{
    private readonly AddisEatsStore _store;
    private readonly JwtOptions _jwt;
    private readonly SymmetricSecurityKey _key;
    private readonly PasswordHasher<AppUser> _passwordHasher = new();

    public AuthService(AddisEatsStore store, IOptions<JwtOptions> jwt, IConfiguration configuration)
    {
        _store = store;
        _jwt = jwt.Value;
        if (_store.Users.Count == 0)
        {
            var customer = new AppUser { Id = 1, Mobile = "0910000001", Role = "Customer" };
            var restaurant = new AppUser { Id = 2, Mobile = "0910000002", Role = "Restaurant" };
            var courier = new AppUser { Id = 3, Mobile = "0910000003", Role = "Courier" };
            customer.PasswordHash = _passwordHasher.HashPassword(customer, "Customer123!");
            restaurant.PasswordHash = _passwordHasher.HashPassword(restaurant, "Restaurant123!");
            courier.PasswordHash = _passwordHasher.HashPassword(courier, "Courier123!");
            _store.Users.AddRange([customer, restaurant, courier]);
        }
        var signingKey = configuration["Jwt:SigningKey"];
        if (string.IsNullOrWhiteSpace(signingKey))
        {
            signingKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
        }
        _key = new SymmetricSecurityKey(Convert.FromBase64String(signingKey));
    }

    public AuthResponse? Register(RegisterRequest request)
    {
        if (_store.Users.Any(x => x.Mobile == request.Mobile))
            return null;
        var user = new AppUser { Id = _store.Users.Count == 0 ? 1 : _store.Users.Max(x => x.Id) + 1, Mobile = request.Mobile };
        user.PasswordHash = _passwordHasher.HashPassword(user, request.Password);
        _store.Users.Add(user);
        return Issue(user);
    }

    public AuthResponse? Login(LoginRequest request)
    {
        var user = _store.Users.FirstOrDefault(x => x.Mobile == request.Mobile);
        if (user is null)
            return null;
        var result = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);
        return result == PasswordVerificationResult.Success || result == PasswordVerificationResult.SuccessRehashNeeded
            ? Issue(user)
            : null;
    }

    public AuthResponse? Refresh(RefreshRequest request)
    {
        if (!_store.RefreshTokens.TryGetValue(request.RefreshToken, out var token) || token.Expiry <= DateTimeOffset.UtcNow)
            return null;
        var user = _store.Users.FirstOrDefault(x => x.Id == token.UserId);
        return user is null ? null : Issue(user);
    }

    public bool Revoke(string refreshToken) => _store.RefreshTokens.Remove(refreshToken);

    private AuthResponse Issue(AppUser user)
    {
        var expires = DateTime.UtcNow.AddMinutes(_jwt.AccessTokenMinutes);
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.UniqueName, user.Mobile),
            new Claim(ClaimTypes.Role, user.Role)
        };
        var credentials = new SigningCredentials(_key, SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(_jwt.Issuer, _jwt.Audience, claims, notBefore: DateTime.UtcNow,
            expires: expires, signingCredentials: credentials);

        var refreshToken = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
        _store.RefreshTokens[refreshToken] = (user.Id, DateTimeOffset.UtcNow.AddDays(14));
        return new AuthResponse(new JwtSecurityTokenHandler().WriteToken(token), refreshToken, expires);
    }
}
