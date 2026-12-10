using AddisEats.Api.Dtos;
using AddisEats.Api.Models;
using AddisEats.OrderBook.Models;

namespace AddisEats.Api.Services;

public sealed class RestaurantService : IRestaurantService
{
    private static readonly IReadOnlyList<Restaurant> Restaurants = CreateRestaurants();

    public Result<IReadOnlyList<RestaurantDto>> Search(RestaurantQuery query)
    {
        if (query.Page < 1 || query.Page > ApiLimits.MaxPageNumber)
        {
            return Result<IReadOnlyList<RestaurantDto>>.Failure(
                "INVALID_PAGE", "Page numbers must be between 1 and 10000.");
        }

        if (query.Limit < 1 || query.Limit > ApiLimits.MaxPageSize)
        {
            return Result<IReadOnlyList<RestaurantDto>>.Failure(
                "INVALID_LIMIT", "Limit must be between 1 and 100.");
        }

        if (query.Areas is null ||
            query.Areas.Count > ApiLimits.MaxAreaFilters ||
            query.Areas.Any(area =>
                string.IsNullOrWhiteSpace(area) || area.Length > 50))
        {
            return Result<IReadOnlyList<RestaurantDto>>.Failure(
                "INVALID_AREA_FILTERS",
                "At most 10 area filters with 50 characters each may be supplied.");
        }

        var restaurants = Restaurants.AsEnumerable();
        if (!string.IsNullOrWhiteSpace(query.Area))
        {
            restaurants = restaurants.Where(restaurant =>
                string.Equals(restaurant.Area, query.Area, StringComparison.OrdinalIgnoreCase));
        }

        if (query.Areas.Count > 0)
        {
            restaurants = restaurants.Where(restaurant =>
                query.Areas.Any(area =>
                    string.Equals(restaurant.Area, area, StringComparison.OrdinalIgnoreCase)));
        }

        if (query.MaxFeeEtb.HasValue)
        {
            restaurants = restaurants.Where(restaurant =>
                restaurant.DeliveryFeeEtb <= query.MaxFeeEtb.Value);
        }

        var skip = (int)Math.Min((long)(query.Page - 1) * query.Limit, int.MaxValue);

        var result = restaurants
            .Skip(skip)
            .Take(query.Limit)
            .Select(restaurant => restaurant.ToDto())
            .ToArray();
        return Result<IReadOnlyList<RestaurantDto>>.Success(result);
    }

    public Result<Restaurant> GetById(int id)
    {
        var restaurant = Restaurants.FirstOrDefault(item => item.Id == id);
        return restaurant is null
            ? Result<Restaurant>.Failure(
                "RESTAURANT_NOT_FOUND", $"Restaurant {id} was not found.")
            : Result<Restaurant>.Success(restaurant);
    }

    private static IReadOnlyList<Restaurant> CreateRestaurants()
    {
        var shiro = new MenuItem(1, "Shiro", "Stew", 120.50m);
        var doroWot = new MenuItem(2, "Doro Wot", "Stew", 250.00m);
        var chechebsa = new MenuItem(3, "Chechebsa", "Breakfast", 95.00m);
        var tibs = new MenuItem(4, "Tibs", "Main", 320.00m);
        var kitfo = new MenuItem(5, "Kitfo", "Main", 275.00m);
        var firfir = new MenuItem(6, "Firfir", "Breakfast", 135.00m);
        var menuItems = new[] { shiro, doroWot, chechebsa, tibs, kitfo, firfir };

        return new[]
        {
            new Restaurant(1, "Bole Injera House", "Bole", "Bole Road", "+251-900-000-001", 35.00m, 0.10m, menuItems),
            new Restaurant(2, "Lomi Kitchen", "Bole", "Atlas Road", "+251-900-000-002", 28.00m, 0.12m, menuItems),
            new Restaurant(3, "Blue Nile Grill", "Bole", "Cameroon Street", "+251-900-000-003", 40.00m, 0.15m, menuItems),
            new Restaurant(4, "Addis Garden Cafe", "Bole", "Airport Road", "+251-900-000-004", 25.00m, 0.10m, menuItems),
            new Restaurant(5, "Selam Vegan Table", "Bole", "Bole Medhanialem", "+251-900-000-005", 30.00m, 0.11m, menuItems),
            new Restaurant(6, "Kazanchis Tibs Corner", "Kazanchis", "Tewodros Square", "+251-900-000-006", 32.00m, 0.12m, menuItems),
            new Restaurant(7, "Lucy Coffee and Kitchen", "Kazanchis", "Churchill Avenue", "+251-900-000-007", 20.00m, 0.10m, menuItems),
            new Restaurant(8, "Meskel Family Restaurant", "Kazanchis", "Meskel Square", "+251-900-000-008", 27.00m, 0.13m, menuItems),
            new Restaurant(9, "Arada Traditional Kitchen", "Piassa", "Ras Mekonnen Avenue", "+251-900-000-009", 24.00m, 0.11m, menuItems),
            new Restaurant(10, "Piassa Wot House", "Piassa", "Tewodros Street", "+251-900-000-010", 22.00m, 0.10m, menuItems),
            new Restaurant(11, "Megenagna Pasta and Grill", "Megenagna", "Megenagna Square", "+251-900-000-011", 35.00m, 0.14m, menuItems),
            new Restaurant(12, "Megenagna Tea Corner", "Megenagna", "C.M.C. Road", "+251-900-000-012", 18.00m, 0.10m, menuItems)
        };
    }
}
