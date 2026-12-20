using AddisEats.Api.Data;
using AddisEats.Api.Models;

namespace AddisEats.Api.Services;

public sealed class RestaurantService(AddisEatsStore store) : IRestaurantService
{
    public RestaurantDto? GetById(int id) => store.Restaurants.FirstOrDefault(x => x.Id == id)?.ToDto();

    public IReadOnlyList<RestaurantDto> Search(RestaurantQuery query)
    {
        IEnumerable<Restaurant> items = store.Restaurants;
        if (!string.IsNullOrWhiteSpace(query.Area))
            items = items.Where(x => x.Area.Equals(query.Area, StringComparison.OrdinalIgnoreCase));
        if (query.Areas.Length > 0)
            items = items.Where(x => query.Areas.Contains(x.Area, StringComparer.OrdinalIgnoreCase));
        if (query.MaxFeeEtb.HasValue)
            items = items.Where(x => x.DeliveryFeeEtb <= query.MaxFeeEtb.Value);

        var page = Math.Max(1, query.Page);
        var limit = Math.Clamp(query.Limit, 1, 100);
        return items.Skip((page - 1) * limit).Take(limit).Select(x => x.ToDto()).ToList();
    }
}
