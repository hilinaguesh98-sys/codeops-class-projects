using System.Collections.Concurrent;
using AddisEats.Api.Models;
using System.Threading;

namespace AddisEats.Api.Services;

public sealed class MenuStore
{
    private readonly ConcurrentDictionary<int, MenuItem> _items = new();
    private int _nextId = 2;

    public MenuStore()
    {
        _items.TryAdd(1, new MenuItem(1, 42, "Doro Wot", 450m));
        _items.TryAdd(2, new MenuItem(2, 42, "Shiro", 250m));
    }

    public IReadOnlyList<MenuItem> GetByRestaurant(int restaurantId) =>
        _items.Values
            .Where(item => item.RestaurantId == restaurantId)
            .OrderBy(item => item.Id)
            .ToArray();

    public bool TryGetById(int id, out MenuItem? item) =>
        _items.TryGetValue(id, out item);

    public MenuItem Create(CreateMenuItemRequest request)
    {
        var id = Interlocked.Increment(ref _nextId);
        var item = new MenuItem(id, request.RestaurantId, request.Name, request.PriceEtb);
        _items.TryAdd(id, item);
        return item;
    }
}
