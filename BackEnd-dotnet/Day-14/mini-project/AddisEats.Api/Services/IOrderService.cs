using AddisEats.Api.Models;
using AddisEats.Api.Authorization;

namespace AddisEats.Api.Services;

public interface IOrderService
{
    Result<OrderDto> GetById(int id);
    Result<OrderAuthorizationResource> GetAuthorizationResource(int id);
    Result<OrderDto> Place(CreateOrderRequest request, int restaurantId, Guid customerId);
    Result<OrderDto> UpdateStatus(int id, UpdateOrderStatusRequest request);
}
