using System.Security.Claims;
using AddisEats.Api.Models;
using AddisEats.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AddisEats.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/orders")]
public sealed class OrdersController : ControllerBase
{
    private readonly IAuthorizationService _authorizationService;
    private readonly OrderStore _orders;

    public OrdersController(IAuthorizationService authorizationService, OrderStore orders)
    {
        _authorizationService = authorizationService;
        _orders = orders;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<OrderResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public ActionResult<IReadOnlyList<OrderResponse>> GetAll()
    {
        var allOrders = _orders.GetAll();
        IEnumerable<OrderResponse> visibleOrders = User.IsInRole("Customer")
            ? allOrders.Where(order => order.CustomerId == User.FindFirstValue("sub"))
            : User.IsInRole("Restaurant")
                ? allOrders.Where(order =>
                    order.RestaurantId.ToString() == User.FindFirstValue("restaurant_id"))
                : [];
        return Ok(visibleOrders.ToArray());
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(OrderResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<OrderResponse>> GetOne(int id)
    {
        if (!_orders.TryGet(id, out var order) || order is null)
        {
            return NotFound(new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = "Order not found"
            });
        }

        var result = await _authorizationService.AuthorizeAsync(User, order, "CanReadOrder");
        return result.Succeeded
            ? Ok(order)
            : Forbid();
    }

    [HttpPost]
    [Authorize(Roles = "Customer")]
    [ProducesResponseType(typeof(OrderResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public ActionResult<OrderResponse> Create(CreateOrderRequest request)
    {
        var subject = User.FindFirstValue("sub");
        if (string.IsNullOrWhiteSpace(subject) ||
            request.RestaurantId <= 0 ||
            request.TotalEtb <= 0)
        {
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Invalid order"
            });
        }

        var order = _orders.Create(subject, request);
        return CreatedAtAction(nameof(GetOne), new { id = order.Id }, order);
    }
}
