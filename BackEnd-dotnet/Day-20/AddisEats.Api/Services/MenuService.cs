using AddisEats.Api.Data;
using AddisEats.Api.Models;
using AddisEats.Api.Options;
using Microsoft.Extensions.Options;

namespace AddisEats.Api.Services;

public sealed class MenuService(AddisEatsStore store, IOptions<MenuOptions> options) : IMenuService
{
    public MenuItem? GetById(int id) => store.Menus.FirstOrDefault(x => x.Id == id);

    public IReadOnlyList<MenuItem> Search(string? category)
    {
        var items = store.Menus.Where(x => x.PriceEtb <= options.Value.MaximumPriceEtb);
        if (!string.IsNullOrWhiteSpace(category))
            items = items.Where(x => x.Category.Equals(category, StringComparison.OrdinalIgnoreCase));
        return items.Take(options.Value.DefaultPageSize).ToList();
    }
}
