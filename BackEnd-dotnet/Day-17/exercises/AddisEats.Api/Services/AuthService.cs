using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using AddisEats.Api.Models;
using Microsoft.IdentityModel.Tokens;

namespace AddisEats.Api.Services;

public sealed class AuthService
{
    private static readonly TimeSpan AccessTokenLifetime = TimeSpan.FromMinutes(15);

    private readonly UserStore _users;
    private readonly string _issuer;
    private readonly string _audience;
    private readonly SigningCredentials _signingCredentials;

    public AuthService(UserStore users, IConfiguration configuration)
    {
        _users = users;
        _issuer = configuration["Jwt:Issuer"]
            ?? throw new InvalidOperationException("Jwt:Issuer must be configured.");
        _audience = configuration["Jwt:Audience"]
            ?? throw new InvalidOperationException("Jwt:Audience must be configured.");
        var key = configuration["Jwt:SigningKey"]
            ?? throw new InvalidOperationException("Jwt:SigningKey must be configured.");
        _signingCredentials = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),
            SecurityAlgorithms.HmacSha256);
    }

    public bool TryRegister(string mobileNumber, string password, out AuthUserResponse? response)
    {
        if (!_users.TryRegister(mobileNumber, password, out var user))
        {
            response = null;
            return false;
        }

        response = ToResponse(user);
        return true;
    }

    public LoginResponse? Login(string mobileNumber, string password)
    {
        if (!_users.TryAuthenticate(mobileNumber, password, out var user) || user is null)
        {
            return null;
        }

        var now = DateTimeOffset.UtcNow;
        var expiresAt = now.Add(AccessTokenLifetime);
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new("role", user.Role.ToString()),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new(JwtRegisteredClaimNames.Iat, now.ToUnixTimeSeconds().ToString(), ClaimValueTypes.Integer64)
        };
        if (user.RestaurantId.HasValue)
        {
            claims.Add(new Claim("restaurant_id", user.RestaurantId.Value.ToString()));
        }
        if (user.RestaurantVerified)
        {
            claims.Add(new Claim("restaurant_verified", "true"));
        }

        var jwt = new JwtSecurityToken(
            issuer: _issuer,
            audience: _audience,
            claims: claims,
            notBefore: now.UtcDateTime,
            expires: expiresAt.UtcDateTime,
            signingCredentials: _signingCredentials);

        return new LoginResponse(
            new JwtSecurityTokenHandler().WriteToken(jwt),
            "Bearer",
            expiresAt,
            ToResponse(user));
    }

    private static AuthUserResponse ToResponse(User user) =>
        new(user.Id, user.EthiopianMobileNumber, user.Role);
}
