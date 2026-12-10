using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using AddisEats.Api.Models;
using Microsoft.IdentityModel.Tokens;

namespace AddisEats.Api.Services;

public enum RefreshStatus
{
    Success,
    Invalid,
    ReplayDetected
}

public enum LogoutStatus
{
    Success,
    Invalid,
    Forbidden
}

public sealed record RefreshResult(RefreshStatus Status, TokenPairResponse? Tokens = null);

public sealed class AuthService
{
    private static readonly TimeSpan AccessTokenLifetime = TimeSpan.FromMinutes(15);
    private static readonly TimeSpan RefreshTokenLifetime = TimeSpan.FromDays(14);

    private readonly UserStore _users;
    private readonly string _issuer;
    private readonly string _audience;
    private readonly SigningCredentials _signingCredentials;
    private readonly Dictionary<string, RefreshTokenRecord> _refreshTokens = new();
    private readonly object _refreshTokenLock = new();

    public AuthService(UserStore users, IConfiguration configuration)
    {
        _users = users;
        _issuer = configuration["Jwt:Issuer"]
            ?? throw new InvalidOperationException("Jwt:Issuer must be configured.");
        _audience = configuration["Jwt:Audience"]
            ?? throw new InvalidOperationException("Jwt:Audience must be configured.");

        var signingKey = configuration["Jwt:SigningKey"];
        if (string.IsNullOrWhiteSpace(signingKey) ||
            Encoding.UTF8.GetByteCount(signingKey) < 32)
        {
            throw new InvalidOperationException(
                "Set Jwt:SigningKey to at least 32 bytes using user-secrets or an environment variable.");
        }

        _signingCredentials = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey)),
            SecurityAlgorithms.HmacSha256);
    }

    public bool TryRegister(RegisterRequest request, out UserResponse? response)
    {
        if (!_users.TryRegister(
            request.Name,
            request.EmailAddress,
            request.EthiopianMobileNumber,
            request.Password,
            out var user) ||
            user is null)
        {
            response = null;
            return false;
        }

        response = ToResponse(user);
        return true;
    }

    public TokenPairResponse? Login(string mobileNumber, string password) =>
        _users.TryAuthenticate(mobileNumber, password, out var user) && user is not null
            ? IssueTokenPair(user)
            : null;

    public RefreshResult Refresh(string refreshToken)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            return new RefreshResult(RefreshStatus.Invalid);
        }

        var presentedHash = HashRefreshToken(refreshToken);
        lock (_refreshTokenLock)
        {
            if (!_refreshTokens.TryGetValue(presentedHash, out var current))
            {
                return new RefreshResult(RefreshStatus.Invalid);
            }

            if (current.RevokedAt.HasValue)
            {
                RevokeActiveTokensForUser(current.UserId);
                return new RefreshResult(RefreshStatus.ReplayDetected);
            }

            if (current.ExpiresAt <= DateTimeOffset.UtcNow ||
                !_users.TryGetById(current.UserId, out var user) ||
                user is null)
            {
                _refreshTokens[presentedHash] = current with
                {
                    RevokedAt = DateTimeOffset.UtcNow
                };
                return new RefreshResult(RefreshStatus.Invalid);
            }

            var pair = IssueTokenPair(user);
            var replacementHash = HashRefreshToken(pair.RefreshToken);
            _refreshTokens[presentedHash] = current with
            {
                RevokedAt = DateTimeOffset.UtcNow,
                ReplacedBy = replacementHash
            };
            return new RefreshResult(RefreshStatus.Success, pair);
        }
    }

    public LogoutStatus Logout(string refreshToken, Guid userId)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            return LogoutStatus.Invalid;
        }

        var tokenHash = HashRefreshToken(refreshToken);
        lock (_refreshTokenLock)
        {
            if (!_refreshTokens.TryGetValue(tokenHash, out var token) ||
                token.RevokedAt.HasValue ||
                token.ExpiresAt <= DateTimeOffset.UtcNow)
            {
                return LogoutStatus.Invalid;
            }

            if (token.UserId != userId)
            {
                return LogoutStatus.Forbidden;
            }

            _refreshTokens[tokenHash] = token with
            {
                RevokedAt = DateTimeOffset.UtcNow
            };
            return LogoutStatus.Success;
        }
    }

    private TokenPairResponse IssueTokenPair(User user)
    {
        var now = DateTimeOffset.UtcNow;
        var accessTokenExpiresAt = now.Add(AccessTokenLifetime);
        var refreshTokenExpiresAt = now.Add(RefreshTokenLifetime);
        var claims = new List<Claim>
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new Claim("name", user.Name),
            new Claim("role", user.Role.ToString())
        };
        if (user.Role == UserRole.Restaurant && user.RestaurantId is int restaurantId)
        {
            claims.Add(new Claim("restaurant_id", restaurantId.ToString()));
            if (user.IsVerifiedRestaurant)
            {
                claims.Add(new Claim("restaurant_verified", "true"));
            }
        }
        var jwt = new JwtSecurityToken(
            issuer: _issuer,
            audience: _audience,
            claims: claims,
            notBefore: now.UtcDateTime,
            expires: accessTokenExpiresAt.UtcDateTime,
            signingCredentials: _signingCredentials);
        var accessToken = new JwtSecurityTokenHandler().WriteToken(jwt);

        var refreshToken = Base64UrlEncoder.Encode(RandomNumberGenerator.GetBytes(64));
        var refreshTokenHash = HashRefreshToken(refreshToken);
        lock (_refreshTokenLock)
        {
            _refreshTokens.Add(
                refreshTokenHash,
                new RefreshTokenRecord(
                    refreshTokenHash,
                    user.Id,
                    refreshTokenExpiresAt));
        }

        return new TokenPairResponse(
            accessToken,
            "Bearer",
            accessTokenExpiresAt,
            refreshToken,
            refreshTokenExpiresAt,
            ToResponse(user));
    }

    private void RevokeActiveTokensForUser(Guid userId)
    {
        var revokedAt = DateTimeOffset.UtcNow;
        foreach (var (tokenHash, token) in _refreshTokens.ToArray())
        {
            if (token.UserId == userId && !token.RevokedAt.HasValue)
            {
                _refreshTokens[tokenHash] = token with { RevokedAt = revokedAt };
            }
        }
    }

    private static string HashRefreshToken(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    private static UserResponse ToResponse(User user) =>
        new(user.Id, user.Name, user.EthiopianMobileNumber, user.Role);

    private sealed record RefreshTokenRecord(
        string TokenHash,
        Guid UserId,
        DateTimeOffset ExpiresAt,
        DateTimeOffset? RevokedAt = null,
        string? ReplacedBy = null);
}
