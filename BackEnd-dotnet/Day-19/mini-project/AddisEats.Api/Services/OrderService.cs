using AddisEats.Api.Models;
using AddisEats.Api.Authorization;

namespace AddisEats.Api.Services;

public sealed class OrderService : IOrderService
{
    private readonly IMenuService _menuService;
    private readonly object _ordersLock = new();
    private readonly List<StoredOrder> _orders =
    [
        new(
            new OrderDto
            {
                Id = 1,
                RestaurantId = 1,
                TotalEtb = 70m,
                Status = OrderStatus.Pending,
                PlacedOnUtc = DateTimeOffset.UtcNow
            },
            Guid.Empty)
    ];

    public event Func<OrderPlacedEvent, CancellationToken, Task>? OrderPlaced;

    public OrderService(IMenuService menuService)
    {
        _menuService = menuService;
    }

    public Result<OrderDto> GetById(int id)
    {
        lock (_ordersLock)
        {
            var order = _orders.FirstOrDefault(x => x.Details.Id == id);
            return order is null
                ? Result<OrderDto>.Failure(
                    "ORDER_NOT_FOUND", $"Order {id} was not found.")
                : Result<OrderDto>.Success(order.Details);
        }
    }

    public Result<OrderAuthorizationResource> GetAuthorizationResource(int id)
    {
        lock (_ordersLock)
        {
            var order = _orders.FirstOrDefault(x => x.Details.Id == id);
            return order is null
                ? Result<OrderAuthorizationResource>.Failure(
                    "ORDER_NOT_FOUND", $"Order {id} was not found.")
                : Result<OrderAuthorizationResource>.Success(
                    new OrderAuthorizationResource(
                        order.CustomerId,
                        order.Details.RestaurantId));
        }
    }

    public async Task<Result<OrderDto>> PlaceAsync(
        CreateOrderRequest request,
        int restaurantId,
        Guid customerId,
        CancellationToken cancellationToken = default)
    {
        if (restaurantId is < 1 or > 12)
        {
            return Result<OrderDto>.Failure(
                "RESTAURANT_NOT_FOUND",
                $"Restaurant {restaurantId} was not found.");
        }

        decimal total = 0m;
        foreach (var line in request.Items)
        {
            var menuResult = _menuService.GetMenuItemById(line.MenuItemId);
            if (!menuResult.IsSuccess)
            {
                return Result<OrderDto>.Failure(
                    menuResult.Error!.Code,
                    menuResult.Error.Message);
            }

            total += menuResult.Value!.Price * line.Quantity;
        }

        if (total < 100m)
        {
            return Result<OrderDto>.Failure(
                "MINIMUM_ORDER_TOTAL",
                "The server-computed order total must be at least 100 ETB.");
        }

        OrderDto order;
        lock (_ordersLock)
        {
            if (_orders.Count >= ApiLimits.MaxStoredOrders)
            {
                return Result<OrderDto>.Failure(
                    "ORDER_CAPACITY_REACHED",
                    $"The order store cannot exceed {ApiLimits.MaxStoredOrders} orders.");
            }

            var id = _orders.Count == 0 ? 1 : _orders.Max(x => x.Details.Id) + 1;
            var details = new OrderDto
            {
                Id = id,
                RestaurantId = restaurantId,
                TotalEtb = total,
                Status = OrderStatus.Pending,
                PlacedOnUtc = DateTimeOffset.UtcNow
            };
            _orders.Add(new StoredOrder(details, customerId));
            order = details;
        }

        var notification = new OrderPlacedEvent(order, customerId);
        var handlers = OrderPlaced;
        if (handlers is not null)
        {
            foreach (var subscriber in handlers.GetInvocationList())
            {
                await ((Func<OrderPlacedEvent, CancellationToken, Task>)subscriber)(
                    notification,
                    cancellationToken);
            }
        }

        return Result<OrderDto>.Success(order);
    }

    public Result<OrderDto> UpdateStatus(int id, UpdateOrderStatusRequest request)
    {
        lock (_ordersLock)
        {
            var index = _orders.FindIndex(x => x.Details.Id == id);
            if (index < 0)
            {
                return Result<OrderDto>.Failure(
                    "ORDER_NOT_FOUND", $"Order {id} was not found.");
            }

            var existing = _orders[index];
            if (existing.Details.Status == OrderStatus.Completed &&
                request.Status == OrderStatus.Cancelled)
            {
                return Result<OrderDto>.Failure(
                    "ORDER_ALREADY_COMPLETED",
                    "An already completed order cannot be cancelled.");
            }

            var updated = existing.Details with { Status = request.Status!.Value };
            _orders[index] = existing with { Details = updated };
            return Result<OrderDto>.Success(updated);
        }
    }

    private sealed record StoredOrder(OrderDto Details, Guid CustomerId);
}
