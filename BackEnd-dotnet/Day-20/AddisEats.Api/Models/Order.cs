using System.ComponentModel.DataAnnotations;
using AddisEats.Api.Attributes;

namespace AddisEats.Api.Models;

public enum OrderStatus { Placed, Preparing, OutForDelivery, Delivered, Cancelled }

public sealed class CreateOrderRequest
{
    [Required(ErrorMessage = "RestaurantId is required.")]
    [Range(1, int.MaxValue, ErrorMessage = "RestaurantId must be a positive integer.")]
    public int RestaurantId { get; init; }

    [Required(ErrorMessage = "CustomerId is required.")]
    [StringLength(128, MinimumLength = 1)]
    public string CustomerId { get; init; } = string.Empty;

    [Required(ErrorMessage = "Phone is required.")]
    [EthiopianMobile(ErrorMessage = "Phone must be a valid Ethiopian 09, 07, or +251 mobile number.")]
    [StringLength(20)]
    public string Phone { get; init; } = string.Empty;

    [Required(ErrorMessage = "DeliveryAddress is required.")]
    [StringLength(300, MinimumLength = 5, ErrorMessage = "DeliveryAddress must be 5–300 characters.")]
    public string DeliveryAddress { get; init; } = string.Empty;

    [EtbAmount(ErrorMessage = "Amount must be positive and have at most two decimal places.")]
    [Range(typeof(decimal), "0.01", "1000000", ErrorMessage = "Amount must be between 0.01 and 1,000,000 ETB.")]
    public decimal AmountEtb { get; init; }

    [Required]
    [MinLength(1, ErrorMessage = "At least one menu item is required.")]
    [MaxLength(100)]
    public int[] MenuItemIds { get; init; } = [];
}

public sealed record OrderResponse(
    int Id,
    int RestaurantId,
    string CustomerId,
    string Phone,
    string DeliveryAddress,
    decimal AmountEtb,
    OrderStatus Status,
    DateTimeOffset CreatedAtUtc,
    int[] MenuItemIds);

public sealed class Order
{
    public int Id { get; init; }
    public int RestaurantId { get; init; }
    public string CustomerId { get; init; } = string.Empty;
    public string Phone { get; init; } = string.Empty;
    public string DeliveryAddress { get; init; } = string.Empty;
    public decimal AmountEtb { get; init; }
    public OrderStatus Status { get; set; } = OrderStatus.Placed;
    public DateTimeOffset CreatedAtUtc { get; init; } = DateTimeOffset.UtcNow;
    public int[] MenuItemIds { get; init; } = [];
    public string? Complaint { get; set; }

    public OrderResponse ToDto() => new(Id, RestaurantId, CustomerId, Phone, DeliveryAddress,
        AmountEtb, Status, CreatedAtUtc, MenuItemIds);
}
