using AddisEats.Api.Data;
using AddisEats.Api.Models;

namespace AddisEats.Api.Services;

public sealed class OrderService(AddisEatsStore store, ILogger<OrderService> logger) : IOrderService
{
    public Order? GetById(int id) => store.Orders.FirstOrDefault(x => x.Id == id);

    public Task<Result<Order>> PlaceAsync(CreateOrderRequest request)
    {
        var restaurant = store.Restaurants.FirstOrDefault(x => x.Id == request.RestaurantId);
        if (restaurant is null)
            return Task.FromResult(new Result<Order>(false, null, new Error("RESTAURANT_NOT_FOUND", "Restaurant was not found.")));
        if (!restaurant.IsOpen)
            return Task.FromResult(new Result<Order>(false, null, new Error("RESTAURANT_CLOSED", "Restaurant is currently closed.")));
        if (request.AmountEtb <= 0 || decimal.Round(request.AmountEtb, 2) != request.AmountEtb)
            return Task.FromResult(new Result<Order>(false, null, new Error("AMOUNT_INVALID", "Amount is invalid.")));

        var order = new Order
        {
            Id = store.Orders.Count == 0 ? 1 : store.Orders.Max(x => x.Id) + 1,
            RestaurantId = request.RestaurantId,
            CustomerId = request.CustomerId,
            Phone = request.Phone,
            DeliveryAddress = request.DeliveryAddress,
            AmountEtb = request.AmountEtb,
            MenuItemIds = request.MenuItemIds
        };
        store.Orders.Add(order);
        logger.LogInformation("Order {OrderId} placed for customer {CustomerId}", order.Id, order.CustomerId);
        return Task.FromResult(new Result<Order>(true, order, null));
    }
}
