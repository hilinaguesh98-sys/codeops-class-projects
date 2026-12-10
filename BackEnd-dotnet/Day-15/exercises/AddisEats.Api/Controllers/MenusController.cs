using AddisEats.Api.Models;
using AddisEats.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AddisEats.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/menus")]
public sealed class MenusController : ControllerBase
{
    private readonly MenuStore _menus;

    public MenusController(MenuStore menus) => _menus = menus;

    [HttpPost]
    [Authorize(Roles = "Restaurant")]
    [ProducesResponseType(typeof(MenuItem), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public ActionResult<MenuItem> Create(CreateMenuItemRequest request) =>
        AddItem(request);

    [HttpPost("verified")]
    [Authorize(Policy = "VerifiedRestaurant")]
    [ProducesResponseType(typeof(MenuItem), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public ActionResult<MenuItem> CreateVerified(CreateMenuItemRequest request) =>
        AddItem(request);

    private ActionResult<MenuItem> AddItem(CreateMenuItemRequest request)
    {
        if (request.RestaurantId <= 0 ||
            string.IsNullOrWhiteSpace(request.Name) ||
            request.PriceEtb <= 0)
        {
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Invalid menu item"
            });
        }

        var item = _menus.Create(request);
        return Created($"/api/v1/restaurants/{request.RestaurantId}/menu", item);
    }
}
