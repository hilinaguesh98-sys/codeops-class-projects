using AddisEats.Api.Models;
using AddisEats.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AddisEats.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/restaurants")]
public sealed class RestaurantsController : ControllerBase
{
    private static readonly RestaurantResponse[] Restaurants =
    [
        new(42, "Demo Restaurant")
    ];

    private readonly MenuStore _menus;

    public RestaurantsController(MenuStore menus) => _menus = menus;

    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(IReadOnlyList<RestaurantResponse>), StatusCodes.Status200OK)]
    public ActionResult<IReadOnlyList<RestaurantResponse>> GetRestaurants() => Ok(Restaurants);

    [HttpGet("{restaurantId:int}/menu")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(IReadOnlyList<MenuItem>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public ActionResult<IReadOnlyList<MenuItem>> GetMenu(int restaurantId)
    {
        if (!Restaurants.Any(restaurant => restaurant.Id == restaurantId))
        {
            return NotFound(new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = "Restaurant not found"
            });
        }

        return Ok(_menus.GetByRestaurant(restaurantId));
    }
}
