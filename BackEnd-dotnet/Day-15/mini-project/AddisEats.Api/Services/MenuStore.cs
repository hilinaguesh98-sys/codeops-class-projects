using AddisEats.OrderBook.Models;
using AddisEats.Api.Models;

namespace AddisEats.Api.Services;

public sealed class MenuStore
{
    private readonly List<MenuItem> _items = new()
    {
        new MenuItem(1, "Shiro", "Stew", 120.50m),
        new MenuItem(2, "Doro Wot", "Stew", 250.00m),
        new MenuItem(3, "Chechebsa", "Breakfast", 95.00m),
        new MenuItem(4, "Tibs", "Main", 320.00m),
        new MenuItem(5, "Kitfo", "Main", 275.00m),
        new MenuItem(6, "Firfir", "Breakfast", 135.00m)
    };

    public IReadOnlyList<MenuItem> GetSnapshot()
    {
        lock (_items)
        {
            return _items.ToArray();
        }
    }

    public bool TryAdd(
        string name,
        string category,
        decimal price,
        out MenuItem? menuItem)
    {
        lock (_items)
        {
            if (_items.Count >= ApiLimits.MaxMenuItems)
            {
                menuItem = null;
                return false;
            }

            var id = _items.Count == 0 ? 1 : _items.Max(item => item.Id) + 1;
            menuItem = new MenuItem(id, name, category, price);
            _items.Add(menuItem);
            return true;
        }
    }
}
