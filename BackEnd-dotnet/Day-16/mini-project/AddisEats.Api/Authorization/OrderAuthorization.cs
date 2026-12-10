using System.Security.Claims;
using AddisEats.Api.Models;
using Microsoft.AspNetCore.Authorization;

namespace AddisEats.Api.Authorization;

public enum OrderOperation
{
    Read,
    Create,
    Update
}

public sealed record OrderAuthorizationResource(Guid CustomerId, int RestaurantId);

public sealed record OrderOperationRequirement(OrderOperation Operation)
    : IAuthorizationRequirement;

public sealed class OrderOwnerHandler
    : AuthorizationHandler<OrderOperationRequirement, OrderAuthorizationResource>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        OrderOperationRequirement requirement,
        OrderAuthorizationResource resource)
    {
        if (requirement.Operation is OrderOperation.Read or OrderOperation.Create &&
            context.User.IsInRole(nameof(UserRole.Customer)) &&
            Guid.TryParse(context.User.FindFirstValue("sub"), out var customerId) &&
            customerId == resource.CustomerId)
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}

public sealed class OrderRestaurantHandler
    : AuthorizationHandler<OrderOperationRequirement, OrderAuthorizationResource>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        OrderOperationRequirement requirement,
        OrderAuthorizationResource resource)
    {
        if (requirement.Operation is OrderOperation.Read or OrderOperation.Update &&
            context.User.IsInRole(nameof(UserRole.Restaurant)) &&
            int.TryParse(context.User.FindFirstValue("restaurant_id"), out var restaurantId) &&
            restaurantId == resource.RestaurantId)
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}
