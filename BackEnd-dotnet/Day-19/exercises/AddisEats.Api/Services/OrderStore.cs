using System.Collections.Concurrent;
using System.Threading;
using AddisEats.Api.Models;

namespace AddisEats.Api.Services;

public sealed class OrderStore
{
    private readonly ConcurrentDictionary<int, OrderResponse> _orders = new();
    private int _nextId;

    public OrderResponse Create(string customerId, CreateOrderRequest request)
    {
        var order = new OrderResponse(
            Interlocked.Increment(ref _nextId),
            customerId,
            request.RestaurantId,
            request.TotalEtb,
            "Pending");
        _orders.TryAdd(order.Id, order);
        return order;
    }

    public IReadOnlyList<OrderResponse> GetAll() => _orders.Values
        .OrderBy(order => order.Id)
        .ToArray();

    public bool TryGet(int id, out OrderResponse? order) =>
        _orders.TryGetValue(id, out order);
}
