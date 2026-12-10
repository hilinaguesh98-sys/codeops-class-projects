using AddisEats.Api.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace AddisEats.Api.Services;

public sealed class OrderPlacedNotificationHandler
{
    private readonly UserStore _users;
    private readonly OrderConfirmedTemplateRenderer _renderer;
    private readonly IEmailSender _emailSender;
    private readonly ILogger<OrderPlacedNotificationHandler> _logger;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public OrderPlacedNotificationHandler(
        UserStore users,
        OrderConfirmedTemplateRenderer renderer,
        IEmailSender emailSender,
        ILogger<OrderPlacedNotificationHandler> logger,
        IHttpContextAccessor httpContextAccessor)
    {
        _users = users;
        _renderer = renderer;
        _emailSender = emailSender;
        _logger = logger;
        _httpContextAccessor = httpContextAccessor;
    }

    public async Task HandleAsync(
        OrderPlacedEvent orderPlaced,
        CancellationToken cancellationToken)
    {
        if (!_users.TryGetById(orderPlaced.CustomerId, out var customer) ||
            customer is null)
        {
            var correlationId =
                _httpContextAccessor.HttpContext?.TraceIdentifier ?? "background";
            _logger.LogWarning(
                "Order confirmation skipped because customer was not found. CorrelationId={CorrelationId}",
                correlationId);
            return;
        }

        try
        {
            var message = _renderer.Render(customer, orderPlaced);
            var idempotencyKey =
                $"order-confirmed:{orderPlaced.Order.Id}:{orderPlaced.Order.PlacedOnUtc.UtcTicks}";
            await _emailSender.SendAsync(message, idempotencyKey, cancellationToken);
        }
        catch (Exception exception)
        {
            var correlationId =
                _httpContextAccessor.HttpContext?.TraceIdentifier ?? "background";
            _logger.LogError(
                "Order confirmation email failed after retries. ExceptionType={ExceptionType} CorrelationId={CorrelationId}",
                exception.GetType().Name,
                correlationId);
        }
    }
}
