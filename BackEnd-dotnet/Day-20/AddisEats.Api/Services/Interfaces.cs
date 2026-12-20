using AddisEats.Api.Models;

namespace AddisEats.Api.Services;

public interface IMenuService
{
    IReadOnlyList<MenuItem> Search(string? category);
    MenuItem? GetById(int id);
}

public interface IRestaurantService
{
    IReadOnlyList<RestaurantDto> Search(RestaurantQuery query);
    RestaurantDto? GetById(int id);
}

public interface IOrderService
{
    Task<Result<Order>> PlaceAsync(CreateOrderRequest request);
    Order? GetById(int id);
}
