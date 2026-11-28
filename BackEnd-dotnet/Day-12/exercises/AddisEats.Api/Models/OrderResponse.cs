namespace AddisEats.Api.Models;

public sealed record OrderResponse(
    int Id,
    string CustomerId,
    int RestaurantId,
    decimal TotalEtb,
    string Status);

public sealed record CreateOrderRequest(int RestaurantId, decimal TotalEtb);
