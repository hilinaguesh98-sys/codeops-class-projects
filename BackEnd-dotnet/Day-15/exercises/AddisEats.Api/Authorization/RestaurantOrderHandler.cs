using System.Security.Claims;
using AddisEats.Api.Models;
using Microsoft.AspNetCore.Authorization;

namespace AddisEats.Api.Authorization;

public sealed class RestaurantOrderHandler
    : AuthorizationHandler<OrderAccessRequirement, OrderResponse>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        OrderAccessRequirement requirement,
        OrderResponse order)
    {
        var restaurantId = context.User.FindFirstValue("restaurant_id");
        if (string.Equals(
            restaurantId,
            order.RestaurantId.ToString(),
            StringComparison.Ordinal))
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}
