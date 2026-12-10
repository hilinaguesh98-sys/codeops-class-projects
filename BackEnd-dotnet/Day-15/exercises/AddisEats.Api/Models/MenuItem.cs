namespace AddisEats.Api.Models;

public sealed record MenuItem(int Id, int RestaurantId, string Name, decimal PriceEtb);

public sealed record CreateMenuItemRequest(int RestaurantId, string Name, decimal PriceEtb);

public sealed record RestaurantResponse(int Id, string Name);
