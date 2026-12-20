using System.Security.Claims;
using AddisEats.Api.Models;
using Microsoft.AspNetCore.Authorization;

namespace AddisEats.Api.Authorization;

public sealed class OrderOperations
{
    public static AuthorizationPolicy Read => new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
}

public sealed class OrderAccessRequirement : IAuthorizationRequirement;

public sealed class OrderOwnerHandler : AuthorizationHandler<OrderAccessRequirement, Order>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        OrderAccessRequirement requirement,
        Order order)
    {
        var subject = context.User.FindFirstValue("sub");
        if (subject == order.CustomerId)
            context.Succeed(requirement);
        return Task.CompletedTask;
    }
}
