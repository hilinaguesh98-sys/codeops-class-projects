using AddisEats.Api.Authorization;
using AddisEats.Api.Data;
using AddisEats.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace AddisEats.Api.Hubs;

[Authorize]
public sealed class OrderHub(AddisEatsStore store, IAuthorizationService authorization) : Hub
{
    public async Task Watch(int orderId)
    {
        var order = store.Orders.FirstOrDefault(x => x.Id == orderId);
        if (order is null)
            throw new HubException("ORDER_NOT_FOUND");
        var result = await authorization.AuthorizeAsync(Context.User!, order, new OrderAccessRequirement());
        if (!result.Succeeded)
            throw new HubException("FORBIDDEN");
        await Groups.AddToGroupAsync(Context.ConnectionId, $"order-{orderId}");
    }

    public sealed record OrderStatusUpdate(int OrderId, OrderStatus Status);
}
