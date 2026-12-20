using System.Diagnostics;

namespace AddisEats.Api.Middleware;

public sealed class CorrelationIdMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = context.Request.Headers["X-Correlation-Id"].FirstOrDefault();
        if (string.IsNullOrWhiteSpace(correlationId))
            correlationId = Guid.NewGuid().ToString("N");
        context.TraceIdentifier = correlationId;
        context.Response.Headers["X-Correlation-Id"] = correlationId;
        await next(context);
    }
}

public sealed class RequestTimingMiddleware(RequestDelegate next, ILogger<RequestTimingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var stopwatch = Stopwatch.StartNew();
        await next(context);
        stopwatch.Stop();
        var elapsed = stopwatch.ElapsedMilliseconds;
        using (logger.BeginScope(new Dictionary<string, object?> { ["CorrelationId"] = context.TraceIdentifier }))
        {
            if (elapsed > 1000)
                logger.LogWarning("Slow request {Method} {Path} responded {Status} in {ElapsedMs}ms",
                    context.Request.Method, context.Request.Path, context.Response.StatusCode, elapsed);
            else
                logger.LogDebug("Request {Method} {Path} responded {Status} in {ElapsedMs}ms",
                    context.Request.Method, context.Request.Path, context.Response.StatusCode, elapsed);
        }
    }
}

public sealed class SecurityHeadersMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context)
    {
        context.Response.Headers["X-Content-Type-Options"] = "nosniff";
        context.Response.Headers["X-Frame-Options"] = "DENY";
        context.Response.Headers["Referrer-Policy"] = "no-referrer";
        context.Response.Headers["Content-Security-Policy"] = "default-src 'none'";
        await next(context);
    }
}
