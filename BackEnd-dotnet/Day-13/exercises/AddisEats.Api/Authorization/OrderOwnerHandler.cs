using System.Security.Claims;
using AddisEats.Api.Models;
using Microsoft.AspNetCore.Authorization;

namespace AddisEats.Api.Authorization;

public sealed class OrderOwnerHandler
    : AuthorizationHandler<OrderAccessRequirement, OrderResponse>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        OrderAccessRequirement requirement,
        OrderResponse order)
    {
        var subject = context.User.FindFirstValue("sub");
        if (string.Equals(subject, order.CustomerId, StringComparison.Ordinal))
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}
