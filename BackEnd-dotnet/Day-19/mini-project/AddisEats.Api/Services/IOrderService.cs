using AddisEats.Api.Models;
using AddisEats.Api.Authorization;

namespace AddisEats.Api.Services;

public interface IOrderService
{
    Result<OrderDto> GetById(int id);
    Result<OrderAuthorizationResource> GetAuthorizationResource(int id);
    Task<Result<OrderDto>> PlaceAsync(
        CreateOrderRequest request,
        int restaurantId,
        Guid customerId,
        CancellationToken cancellationToken = default);
    Result<OrderDto> UpdateStatus(int id, UpdateOrderStatusRequest request);
}
