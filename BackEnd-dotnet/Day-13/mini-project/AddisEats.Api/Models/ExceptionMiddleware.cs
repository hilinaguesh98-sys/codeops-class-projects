using Microsoft.Extensions.Logging;

namespace AddisEats.Api.Models;

public sealed class ExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionMiddleware> _logger;

    public ExceptionMiddleware(
        RequestDelegate next,
        ILogger<ExceptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception exception)
        {
            var (statusCode, code, title, detail) = exception is BadHttpRequestException
                {
                    StatusCode: StatusCodes.Status413PayloadTooLarge
                }
                ? (
                    StatusCodes.Status413PayloadTooLarge,
                    "REQUEST_TOO_LARGE",
                    "Request body too large",
                    $"The request body must not exceed {ApiLimits.MaxRequestBodyBytes} bytes.")
                : (
                    StatusCodes.Status500InternalServerError,
                    "INTERNAL_SERVER_ERROR",
                    "Internal server error",
                    "An unexpected server error occurred.");

            if (statusCode == StatusCodes.Status500InternalServerError)
            {
                _logger.LogError(
                    "Unhandled request exception of type {ExceptionType}. CorrelationId={CorrelationId}",
                    exception.GetType().Name,
                    context.TraceIdentifier);
            }
            else
            {
                _logger.LogWarning(
                    "Rejected oversized request. CorrelationId={CorrelationId}",
                    context.TraceIdentifier);
            }

            context.Response.Clear();
            context.Response.StatusCode = statusCode;
            var problem = ApiProblem.Create(
                statusCode,
                code,
                title,
                detail,
                context.Request.Path);
            problem.Extensions["correlationId"] = context.TraceIdentifier;

            context.Response.ContentType = "application/problem+json";
            await context.Response.WriteAsJsonAsync(problem);
        }
    }
}
