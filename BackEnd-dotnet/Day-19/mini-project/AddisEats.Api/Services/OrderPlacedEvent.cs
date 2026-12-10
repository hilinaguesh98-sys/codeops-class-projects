using AddisEats.Api.Models;

namespace AddisEats.Api.Services;

public sealed record OrderPlacedEvent(OrderDto Order, Guid CustomerId);
