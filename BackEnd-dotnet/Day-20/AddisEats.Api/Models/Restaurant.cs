namespace AddisEats.Api.Models;

public sealed record RestaurantDto(int Id, string Name, string Area, decimal DeliveryFeeEtb, bool IsOpen);

public sealed class Restaurant
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Area { get; init; } = string.Empty;
    public decimal DeliveryFeeEtb { get; init; }
    public bool IsOpen { get; init; }
}

public static class RestaurantMapper
{
    public static RestaurantDto ToDto(this Restaurant restaurant) =>
        new(restaurant.Id, restaurant.Name, restaurant.Area, restaurant.DeliveryFeeEtb, restaurant.IsOpen);
}

public sealed class RestaurantQuery
{
    public string? Area { get; init; }
    public decimal? MaxFeeEtb { get; init; }
    public int Page { get; init; } = 1;
    public int Limit { get; init; } = 10;
    public string[] Areas { get; init; } = [];
}
