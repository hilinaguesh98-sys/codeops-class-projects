using AddisEats.Api.Models;
using AddisEats.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Authorization;
using AddisEats.Api.Authorization;
using Microsoft.AspNetCore.RateLimiting;
using System.ComponentModel.DataAnnotations;

namespace AddisEats.Api.Controllers;

/// <summary>Creates, retrieves, and updates AddisEats orders.</summary>
[ApiController]
[Authorize]
[EnableRateLimiting("Ordering")]
[Route("api/v1/orders")]
[Tags("Orders")]
public sealed class OrdersController : ControllerBase
{
    private readonly IOrderService _service;
    private readonly IAuthorizationService _authorizationService;

    public OrdersController(
        IOrderService service,
        IAuthorizationService authorizationService)
    {
        _service = service;
        _authorizationService = authorizationService;
    }

    /// <summary>Gets an order by its identifier.</summary>
    /// <param name="id">Unique order identifier.</param>
    /// <response code="200">Returns the requested order.</response>
    /// <response code="400">The query contains an unsupported parameter.</response>
    /// <response code="401">A valid bearer access token is required.</response>
    /// <response code="403">The order belongs to another customer or restaurant.</response>
    /// <response code="404">No order exists with this identifier.</response>
    /// <response code="429">The caller exceeded the ordering rate limit.</response>
    /// <response code="500">An unexpected server error occurred.</response>
    [HttpGet("{id:int}")]
    [Authorize(Roles = "Customer,Restaurant")]
    [RejectUnknownQuery]
    [ProducesResponseType(typeof(OrderDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<OrderDto>> GetById(int id)
    {
        var accessResource = _service.GetAuthorizationResource(id);
        if (!accessResource.IsSuccess)
        {
            return NotFound(ApiProblem.Create(
                StatusCodes.Status404NotFound,
                accessResource.Error!.Code,
                "Order not found",
                accessResource.Error.Message,
                HttpContext.Request.Path));
        }

        var authorization = await _authorizationService.AuthorizeAsync(
            User,
            accessResource.Value,
            new OrderOperationRequirement(OrderOperation.Read));
        if (!authorization.Succeeded)
        {
            return Forbid();
        }

        var order = _service.GetById(id);
        return !order.IsSuccess
            ? NotFound(ApiProblem.Create(
                404, order.Error!.Code, "Order not found",
                order.Error.Message, HttpContext.Request.Path))
            : Ok(order.Value);
    }

    /// <summary>Creates an order using server-calculated menu prices.</summary>
    /// <param name="restaurantId">Restaurant selected for this order.</param>
    /// <param name="request">Delivery address and menu item quantities.</param>
    /// <response code="201">Returns the created order and its resource location.</response>
    /// <response code="400">The request body or query parameters are invalid.</response>
    /// <response code="401">A valid bearer access token is required.</response>
    /// <response code="403">Only a customer can create an order for their own account.</response>
    /// <response code="404">The restaurant or a menu item does not exist.</response>
    /// <response code="422">The calculated order total is below the minimum.</response>
    /// <response code="413">The request body exceeds 64 KiB.</response>
    /// <response code="415">The request content type is unsupported.</response>
    /// <response code="429">The caller exceeded the ordering rate limit.</response>
    /// <response code="503">The bounded order store is full.</response>
    /// <response code="500">An unexpected server error occurred.</response>
    [HttpPost]
    [Authorize(Roles = "Customer")]
    [RejectUnknownQuery("restaurantId")]
    [ProducesResponseType(typeof(OrderDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status413PayloadTooLarge)]
    [ProducesResponseType(StatusCodes.Status415UnsupportedMediaType)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<OrderDto>> Create(
        [FromQuery, Range(1, 12)] int restaurantId,
        [FromBody] CreateOrderRequest request)
    {
        if (!Guid.TryParse(User.FindFirst("sub")?.Value, out var customerId))
        {
            return Forbid();
        }

        var accessResource = new OrderAuthorizationResource(
            customerId,
            restaurantId);
        var authorization = await _authorizationService.AuthorizeAsync(
            User,
            accessResource,
            new OrderOperationRequirement(OrderOperation.Create));
        if (!authorization.Succeeded)
        {
            return Forbid();
        }

        if (restaurantId == 1 && request.Items.Sum(item => item.Quantity) > 10)
        {
            return BadRequest(ApiProblem.Create(
                StatusCodes.Status400BadRequest,
                "INVALID_MODEL",
                "Invalid order",
                "Restaurant 1 is limited to 10 units per order.",
                HttpContext.Request.Path));
        }

        var result = await _service.PlaceAsync(
            request,
            restaurantId,
            customerId,
            HttpContext.RequestAborted);
        if (!result.IsSuccess)
        {
            var status = result.Error!.Code switch
            {
                "RESTAURANT_NOT_FOUND" or "MENU_ITEM_NOT_FOUND" =>
                    StatusCodes.Status404NotFound,
                "MINIMUM_ORDER_TOTAL" =>
                    StatusCodes.Status422UnprocessableEntity,
                "ORDER_CAPACITY_REACHED" =>
                    StatusCodes.Status503ServiceUnavailable,
                _ => StatusCodes.Status400BadRequest
            };
            return StatusCode(status, ApiProblem.Create(
                status, result.Error.Code, "Order could not be placed",
                result.Error.Message, HttpContext.Request.Path));
        }

        return CreatedAtAction(nameof(GetById),
            new { id = result.Value!.Id }, result.Value);
    }

    /// <summary>Updates the status of an existing order.</summary>
    /// <param name="id">Unique order identifier.</param>
    /// <param name="request">The requested status transition.</param>
    /// <response code="204">The order status was updated.</response>
    /// <response code="400">The request body or query parameters are invalid.</response>
    /// <response code="401">A valid bearer access token is required.</response>
    /// <response code="403">The caller does not manage this order's restaurant.</response>
    /// <response code="404">No order exists with this identifier.</response>
    /// <response code="409">The requested transition conflicts with the order state.</response>
    /// <response code="413">The request body exceeds 64 KiB.</response>
    /// <response code="415">The request content type is unsupported.</response>
    /// <response code="429">The caller exceeded the ordering rate limit.</response>
    /// <response code="500">An unexpected server error occurred.</response>
    [HttpPatch("{id:int}")]
    [Authorize(Roles = "Restaurant")]
    [RejectUnknownQuery]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status413PayloadTooLarge)]
    [ProducesResponseType(StatusCodes.Status415UnsupportedMediaType)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> UpdateStatus(
        int id,
        [FromBody] UpdateOrderStatusRequest request)
    {
        var accessResource = _service.GetAuthorizationResource(id);
        if (!accessResource.IsSuccess)
        {
            return NotFound(ApiProblem.Create(
                StatusCodes.Status404NotFound,
                accessResource.Error!.Code,
                "Order not found",
                accessResource.Error.Message,
                HttpContext.Request.Path));
        }

        var authorization = await _authorizationService.AuthorizeAsync(
            User,
            accessResource.Value,
            new OrderOperationRequirement(OrderOperation.Update));
        if (!authorization.Succeeded)
        {
            return Forbid();
        }

        var result = _service.UpdateStatus(id, request);
        if (!result.IsSuccess)
        {
            var status = result.Error!.Code switch
            {
                "ORDER_NOT_FOUND" => StatusCodes.Status404NotFound,
                "ORDER_ALREADY_COMPLETED" => StatusCodes.Status409Conflict,
                _ => StatusCodes.Status400BadRequest
            };
            return StatusCode(status, ApiProblem.Create(
                status, result.Error.Code, "Order status could not be updated",
                result.Error.Message, HttpContext.Request.Path));
        }
        return NoContent();
    }
}