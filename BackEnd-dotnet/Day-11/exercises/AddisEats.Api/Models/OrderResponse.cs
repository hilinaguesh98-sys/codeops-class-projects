namespace AddisEats.Api.Models;

public sealed record OrderResponse(
    int Id,
    int RestaurantId,
    decimal TotalEtb,
    string Status);
