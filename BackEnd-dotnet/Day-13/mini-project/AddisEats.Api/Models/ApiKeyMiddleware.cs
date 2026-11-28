using System.Security.Cryptography;
using System.Text;

namespace AddisEats.Api.Models;

public sealed class ApiKeyMiddleware
{
    public const string HeaderName = "X-Admin-Key";
    private readonly RequestDelegate _next;
    private readonly byte[] _expectedKey;

    public ApiKeyMiddleware(RequestDelegate next, IConfiguration configuration)
    {
        _next = next;
        var configuredKey = configuration["Admin:ApiKey"]
            ?? throw new InvalidOperationException("Admin:ApiKey must be configured.");
        _expectedKey = Encoding.UTF8.GetBytes(configuredKey);
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var providedKey = Encoding.UTF8.GetBytes(
            context.Request.Headers[HeaderName].ToString());
        if (providedKey.Length == 0 ||
            !CryptographicOperations.FixedTimeEquals(providedKey, _expectedKey))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            context.Response.ContentType = "application/problem+json";
            await context.Response.WriteAsJsonAsync(ApiProblem.Create(
                StatusCodes.Status401Unauthorized,
                "UNAUTHENTICATED",
                "Admin API key is required",
                "Provide a valid X-Admin-Key header.",
                context.Request.Path));
            return;
        }

        await _next(context);
    }
}
