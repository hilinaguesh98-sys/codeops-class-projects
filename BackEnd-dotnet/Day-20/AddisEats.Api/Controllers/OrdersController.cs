using AddisEats.Api.Authorization;
using AddisEats.Api.Models;
using AddisEats.Api.Notifications;
using AddisEats.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AddisEats.Api.Controllers;

[ApiController]
[Route("api/v1/orders")]
[Authorize]
public sealed class OrdersController(
    IOrderService service,
    IAuthorizationService authorization,
    NotificationQueue notifications) : ControllerBase
{
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(OrderResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<OrderResponse>> GetById(int id)
    {
        var order = service.GetById(id);
        if (order is null)
            return NotFound(new Error("ORDER_NOT_FOUND", "Order was not found."));

        var result = await authorization.AuthorizeAsync(User, order, new OrderAccessRequirement());
        if (!result.Succeeded)
            return Forbid();
        return Ok(order.ToDto());
    }

    [HttpPost]
    [ProducesResponseType(typeof(OrderResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<OrderResponse>> Place([FromBody] CreateOrderRequest request)
    {
        var subject = User.FindFirst("sub")?.Value;
        if (!string.IsNullOrEmpty(subject))
        {
            request = new CreateOrderRequest
            {
                RestaurantId = request.RestaurantId,
                CustomerId = subject,
                Phone = request.Phone,
                DeliveryAddress = request.DeliveryAddress,
                AmountEtb = request.AmountEtb,
                MenuItemIds = request.MenuItemIds
            };
        }
        var result = await service.PlaceAsync(request);
        if (!result.IsSuccess)
        {
            return result.Error!.Code switch
            {
                "RESTAURANT_NOT_FOUND" => NotFound(result.Error),
                "RESTAURANT_CLOSED" => Conflict(result.Error),
                "AMOUNT_INVALID" => BadRequest(result.Error),
                _ => BadRequest(result.Error)
            };
        }

        var order = result.Value!;
        await notifications.EnqueueAsync(new EmailMessage(
            To: $"customer-{order.CustomerId}@example.local",
            Subject: $"Addis Eats order #{order.Id}",
            HtmlBody: $"<p>Order <strong>#{order.Id}</strong> placed. Total: {order.AmountEtb:F2} ETB.</p>",
            TextBody: $"Order #{order.Id} placed. Total: {order.AmountEtb:F2} ETB."));

        return CreatedAtAction(nameof(GetById), new { id = order.Id }, order.ToDto());
    }
}
